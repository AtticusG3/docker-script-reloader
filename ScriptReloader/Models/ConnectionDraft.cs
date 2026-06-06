namespace ScriptReloader.Models;

/// <summary>SSH connection fields gathered from saved session, defaults, or the connect form.</summary>
public sealed class ConnectionDraft
{
    public string Host { get; set; } = "";

    public int Port { get; set; } = 22;

    public string Username { get; set; } = "";

    public string Password { get; set; } = "";

    public bool Remember { get; set; }

    public bool HasRequiredFields =>
        !string.IsNullOrWhiteSpace(Host)
        && !string.IsNullOrWhiteSpace(Username)
        && !string.IsNullOrWhiteSpace(Password);

    public bool TryApplyPortFromForm(string portText, out string? error)
    {
        var text = portText.Trim();
        if (string.IsNullOrEmpty(text))
        {
            Port = 22;
            error = null;
            return true;
        }

        if (!int.TryParse(text, out var port) || port is < 1 or > 65535)
        {
            error = "Port must be a number between 1 and 65535.";
            return false;
        }

        Port = port;
        error = null;
        return true;
    }

    public bool TryValidatePort(out string? error)
    {
        if (Port is < 1 or > 65535)
        {
            error = "Port must be a number between 1 and 65535.";
            return false;
        }

        error = null;
        return true;
    }

    public bool TryValidateForConnect(out string? error)
    {
        if (!HasRequiredFields)
        {
            error = "Host, user, and password are required.";
            return false;
        }

        if (!TryValidatePort(out error))
        {
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>
    /// Reads trimmed form fields. Empty password uses <paramref name="configuredDefaultPassword"/> when set;
    /// <paramref name="usingConfiguredPassword"/> is true when that fallback applied.
    /// </summary>
    public bool TryReadFromForm(
        string host,
        string portText,
        string username,
        string formPassword,
        string? configuredDefaultPassword,
        bool remember,
        out string? error,
        out bool usingConfiguredPassword)
    {
        if (!TryReadFormFields(host, portText, username, formPassword, configuredDefaultPassword, remember, out error))
        {
            usingConfiguredPassword = false;
            return false;
        }

        usingConfiguredPassword = IsUsingConfiguredPassword(formPassword, configuredDefaultPassword);

        if (!TryValidateForConnect(out error))
        {
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>
    /// Reads form fields for session persistence. Uses the same port rules as connect (empty port becomes 22;
    /// invalid port text is rejected). Does not require host, user, or password.
    /// </summary>
    public bool TryReadFromFormForSave(
        string host,
        string portText,
        string username,
        string formPassword,
        string? configuredDefaultPassword,
        bool remember,
        out string? error)
    {
        return TryReadFormFields(host, portText, username, formPassword, configuredDefaultPassword, remember, out error);
    }

    private bool TryReadFormFields(
        string host,
        string portText,
        string username,
        string formPassword,
        string? configuredDefaultPassword,
        bool remember,
        out string? error)
    {
        Host = host.Trim();
        Username = username.Trim();
        Remember = remember;
        Password = formPassword;

        if (string.IsNullOrEmpty(Password) && !string.IsNullOrEmpty(configuredDefaultPassword))
        {
            Password = configuredDefaultPassword;
        }

        if (!TryApplyPortFromForm(portText, out error))
        {
            return false;
        }

        error = null;
        return true;
    }

    private static bool IsUsingConfiguredPassword(string formPassword, string? configuredDefaultPassword) =>
        string.IsNullOrEmpty(formPassword) && !string.IsNullOrEmpty(configuredDefaultPassword);
}
