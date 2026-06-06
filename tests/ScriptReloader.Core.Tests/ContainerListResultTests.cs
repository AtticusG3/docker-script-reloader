using ScriptReloader.Models;

namespace ScriptReloader.Core.Tests;

public sealed class ContainerListResultTests
{
    [Fact]
    public void FormatWarnings_ReturnsNullWhenClean()
    {
        var result = new ContainerListResult([], 0, 0);
        Assert.Null(result.FormatWarnings());
        Assert.False(result.HasWarnings);
    }

    [Fact]
    public void FormatWarnings_SummarizesParseAndSkipCounts()
    {
        var result = new ContainerListResult([], ParseFailures: 2, SkippedWithoutLifecycleTarget: 1);
        Assert.Equal(
            "2 line(s) could not be parsed; 1 row(s) missing id/name omitted.",
            result.FormatWarnings());
    }

    [Theory]
    [InlineData("OK", null, "OK")]
    [InlineData("OK", "warn.", "OK Warning: warn.")]
    public void AppendWarningToStatus_FormatsConsistently(string status, string? warning, string expected)
    {
        Assert.Equal(expected, ContainerListResult.AppendWarningToStatus(status, warning));
    }
}
