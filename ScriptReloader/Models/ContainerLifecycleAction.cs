namespace ScriptReloader.Models;

/// <summary>UI labels and docker verb for a batched container lifecycle action.</summary>
public sealed record ContainerLifecycleAction(
    string ConfirmVerb,
    string DialogTitle,
    string ProgressGerund,
    string DockerCliVerb,
    string ErrorDialogTitle,
    string FailedStatusPhrase,
    string DoneSummaryNoun)
{
    public static readonly ContainerLifecycleAction Stop = new(
        "Stop", "Stop", "Stopping", "stop", "Docker stop", "Stop failed.", "Stop");

    public static readonly ContainerLifecycleAction Start = new(
        "Start", "Start", "Starting", "start", "Docker start", "Start failed.", "Start");

    public static readonly ContainerLifecycleAction Restart = new(
        "Restart", "Restart", "Restarting", "restart", "Docker restart", "Restart failed.", "Restart");
}
