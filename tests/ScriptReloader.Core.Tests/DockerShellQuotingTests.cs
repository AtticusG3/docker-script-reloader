using ScriptReloader.Services;

namespace ScriptReloader.Core.Tests;

public sealed class DockerShellQuotingTests
{
    [Theory]
    [InlineData("abc", "abc")]
    [InlineData("my-container", "my-container")]
    [InlineData("it's", "it'\\''s")]
    [InlineData("a'b'c", "a'\\''b'\\''c")]
    public void EscapeForSingleQuotedUnixShell_EscapesEmbeddedQuotes(string input, string expected)
    {
        Assert.Equal(expected, DockerShellQuoting.EscapeForSingleQuotedUnixShell(input));
    }

    [Fact]
    public void BuildQuotedContainerArgs_JoinsMultipleIds()
    {
        var args = DockerShellQuoting.BuildQuotedContainerArgs(["abc123", "web"]);
        Assert.Equal("'abc123' 'web'", args);
    }

    [Fact]
    public void BuildQuotedContainerArgs_RejectsEmptyList()
    {
        Assert.Throws<ArgumentException>(() => DockerShellQuoting.BuildQuotedContainerArgs([]));
    }

    [Fact]
    public void BuildQuotedContainerArgs_RejectsBlankEntry()
    {
        Assert.Throws<ArgumentException>(() => DockerShellQuoting.BuildQuotedContainerArgs(["ok", "  "]));
    }
}
