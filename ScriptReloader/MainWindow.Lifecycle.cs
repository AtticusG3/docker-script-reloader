using System.Windows;
using ScriptReloader.Models;
using ScriptReloader.Ui;

namespace ScriptReloader;

public partial class MainWindow
{
    /// <summary>
    /// One SSH round-trip: <c>docker stop|start|restart</c> with every selected id/name as its own quoted argument.
    /// </summary>
    private async Task RunBatchedLifecycleAsync(
        ContainerLifecycleAction action,
        Func<IReadOnlyList<string>, TimeSpan, CancellationToken, Task> invoke)
    {
        var selected = ContainersGrid.SelectedItems.OfType<ContainerInfo>().Where(static c => c.CanRunLifecycle).ToList();
        if (selected.Count == 0)
        {
            return;
        }

        var confirmText = ContainerActionMessages.BuildConfirmMessage(action.ConfirmVerb, selected);
        var confirm = MessageBox.Show(
            this,
            confirmText,
            action.DialogTitle,
            MessageBoxButton.OKCancel,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.OK)
        {
            return;
        }

        var targets = selected.ConvertAll(static c => c.RestartTarget);

        await RunUiOperationAsync(
                targets.Count == 1
                    ? $"{action.ProgressGerund} {selected[0].DisplayName}..."
                    : $"{action.ProgressGerund} {targets.Count} containers (one docker {action.DockerCliVerb})...",
                async token =>
                {
                    await invoke(targets, OperationTimeout, token).ConfigureAwait(true);
                    SetStatus("Refreshing...");
                    var listWarning = await RefreshContainersAsync(token).ConfigureAwait(true);
                    SetStatus(ContainerListResult.AppendWarningToStatus(
                        $"{action.DoneSummaryNoun} issued for {targets.Count} container(s). {_containers.Count} listed.",
                        listWarning));
                },
                action.ErrorDialogTitle,
                action.FailedStatusPhrase)
            .ConfigureAwait(true);
    }

    private async void StopButton_OnClick(object sender, RoutedEventArgs e)
    {
        await RunBatchedLifecycleAsync(
                ContainerLifecycleAction.Stop,
                (ids, to, ct) => _sshDocker.StopContainersAsync(ids, to, ct))
            .ConfigureAwait(true);
    }

    private async void StartButton_OnClick(object sender, RoutedEventArgs e)
    {
        await RunBatchedLifecycleAsync(
                ContainerLifecycleAction.Start,
                (ids, to, ct) => _sshDocker.StartContainersAsync(ids, to, ct))
            .ConfigureAwait(true);
    }

    private async void RestartButton_OnClick(object sender, RoutedEventArgs e)
    {
        await RunBatchedLifecycleAsync(
                ContainerLifecycleAction.Restart,
                (ids, to, ct) => _sshDocker.RestartContainersAsync(ids, to, ct))
            .ConfigureAwait(true);
    }
}
