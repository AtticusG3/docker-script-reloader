using ScriptReloader.Models;

namespace ScriptReloader.Core.Tests;

public sealed class ConnectionDraftTests
{
    [Theory]
    [InlineData("", 22)]
    [InlineData("  ", 22)]
    [InlineData("2222", 2222)]
    public void TryApplyPortFromForm_AcceptsEmptyOrValid(string portText, int expectedPort)
    {
        var draft = new ConnectionDraft { Port = 99 };
        Assert.True(draft.TryApplyPortFromForm(portText, out var error));
        Assert.Null(error);
        Assert.Equal(expectedPort, draft.Port);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("70000")]
    [InlineData("abc")]
    public void TryApplyPortFromForm_RejectsInvalid(string portText)
    {
        var draft = new ConnectionDraft { Port = 22 };
        Assert.False(draft.TryApplyPortFromForm(portText, out var error));
        Assert.Equal("Port must be a number between 1 and 65535.", error);
        Assert.Equal(22, draft.Port);
    }

    [Fact]
    public void TryReadFromFormForSave_RejectsInvalidPort()
    {
        var draft = new ConnectionDraft();
        Assert.False(draft.TryReadFromFormForSave(
            "host", "bad", "user", "pw", null, remember: true, out var error));
        Assert.Equal("Port must be a number between 1 and 65535.", error);
    }

    [Fact]
    public void TryReadFromFormForSave_UsesSamePortRulesAsConnect()
    {
        var draft = new ConnectionDraft();
        Assert.True(draft.TryReadFromFormForSave(
            " h ", "", " u ", "", "configured", remember: true, out _));
        Assert.Equal("h", draft.Host);
        Assert.Equal("u", draft.Username);
        Assert.Equal(22, draft.Port);
        Assert.Equal("configured", draft.Password);
        Assert.True(draft.Remember);
    }

    [Fact]
    public void TryReadFromForm_RequiresHostUserPassword()
    {
        var draft = new ConnectionDraft();
        Assert.False(draft.TryReadFromForm(
            "", "22", "", "", null, remember: false, out var error, out _));
        Assert.Equal("Host, user, and password are required.", error);
    }

    [Fact]
    public void TryReadFromForm_ReportsConfiguredPasswordFallback()
    {
        var draft = new ConnectionDraft();
        Assert.True(draft.TryReadFromForm(
            "host", "22", "user", "", "secret", remember: false, out _, out var usingConfigured));
        Assert.True(usingConfigured);
        Assert.Equal("secret", draft.Password);
    }
}
