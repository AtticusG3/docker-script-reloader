using ScriptReloader.Models;

namespace ScriptReloader.Ui;

internal static class ContainerActionMessages
{
    public static string BuildConfirmMessage(string verb, IReadOnlyList<ContainerInfo> items)
    {
        if (items.Count == 0)
        {
            return "";
        }

        if (items.Count == 1)
        {
            var c = items[0];
            return $"{verb} container \"{c.DisplayName}\" ({c.RestartTarget})?";
        }

        const int maxList = 12;
        var lines = items.Take(maxList).Select(c => $"- {c.DisplayName}");
        var body = string.Join(Environment.NewLine, lines);
        if (items.Count > maxList)
        {
            body += $"{Environment.NewLine}... and {items.Count - maxList} more.";
        }

        return $"{verb} {items.Count} containers?{Environment.NewLine}{Environment.NewLine}{body}";
    }
}
