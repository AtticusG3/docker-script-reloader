namespace ScriptReloader.Services;

/// <summary>POSIX single-quoted shell argument building for remote docker commands.</summary>
public static class DockerShellQuoting
{
    /// <summary>Wrap for use inside single-quoted POSIX shell argument.</summary>
    public static string EscapeForSingleQuotedUnixShell(string value) =>
        value.Replace("'", "'\\''", StringComparison.Ordinal);

    /// <summary>Space-separated single-quoted container ids/names for POSIX shell.</summary>
    public static string BuildQuotedContainerArgs(IReadOnlyList<string> containerIdsOrNames)
    {
        ArgumentNullException.ThrowIfNull(containerIdsOrNames);
        if (containerIdsOrNames.Count == 0)
        {
            throw new ArgumentException("At least one container id or name is required.", nameof(containerIdsOrNames));
        }

        var parts = new List<string>(containerIdsOrNames.Count);
        foreach (var raw in containerIdsOrNames)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                throw new ArgumentException("Container id or name cannot be empty.", nameof(containerIdsOrNames));
            }

            parts.Add($"'{EscapeForSingleQuotedUnixShell(raw)}'");
        }

        return string.Join(" ", parts);
    }
}
