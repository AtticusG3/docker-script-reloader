using ScriptReloader.Models;

namespace ScriptReloader.Ui;

internal static class SessionLoadMessages
{
    public static string DisconnectedPrompt(SessionLoadStatus status, string? sessionError) =>
        status == SessionLoadStatus.Invalid
            ? $"Disconnected. {sessionError} Enter credentials and Connect."
            : "Disconnected. Enter host and credentials, then Connect.";
}
