namespace ScriptReloader.Models;

public sealed record ContainerListResult(
    IReadOnlyList<ContainerInfo> Containers,
    int ParseFailures,
    int SkippedWithoutLifecycleTarget)
{
    public bool HasWarnings => ParseFailures > 0 || SkippedWithoutLifecycleTarget > 0;

    /// <summary>Operator-facing summary when some docker ps lines failed or rows were omitted.</summary>
    public string? FormatWarnings()
    {
        if (!HasWarnings)
        {
            return null;
        }

        var parts = new List<string>();
        if (ParseFailures > 0)
        {
            parts.Add($"{ParseFailures} line(s) could not be parsed");
        }

        if (SkippedWithoutLifecycleTarget > 0)
        {
            parts.Add($"{SkippedWithoutLifecycleTarget} row(s) missing id/name omitted");
        }

        return string.Join("; ", parts) + ".";
    }

    public static string AppendWarningToStatus(string status, string? warning) =>
        warning is null ? status : $"{status} Warning: {warning}";
}
