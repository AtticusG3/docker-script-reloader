using System.Windows;
using ScriptReloader.Models;

namespace ScriptReloader;

public partial class MainWindow
{
    private async void RefreshButton_OnClick(object sender, RoutedEventArgs e)
    {
        await RunUiOperationAsync(
                "Refreshing...",
                async token =>
                {
                    var listWarning = await RefreshContainersAsync(token).ConfigureAwait(true);
                    SetStatus(ContainerListResult.AppendWarningToStatus(
                        $"Refreshed. {_containers.Count} container(s).",
                        listWarning));
                },
                "Docker",
                "Refresh failed.")
            .ConfigureAwait(true);
    }

    private async void RestartAllRunningButton_OnClick(object sender, RoutedEventArgs e)
    {
        const string confirmMessage =
            "Restart every running container on the remote host? This runs: docker restart $(docker ps -q)";
        var confirm = MessageBox.Show(
            this,
            confirmMessage,
            "Restart all running",
            MessageBoxButton.OKCancel,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.OK)
        {
            return;
        }

        await RunUiOperationAsync(
                "Restarting all running containers...",
                async token =>
                {
                    await _sshDocker.RestartAllRunningContainersAsync(OperationTimeout, token).ConfigureAwait(true);
                    SetStatus("Refreshing...");
                    var listWarning = await RefreshContainersAsync(token).ConfigureAwait(true);
                    SetStatus(ContainerListResult.AppendWarningToStatus(
                        $"Restart all running completed. {_containers.Count} container(s) listed.",
                        listWarning));
                },
                "Docker restart all",
                "Restart all running failed.")
            .ConfigureAwait(true);
    }

    private async Task<string?> RefreshContainersAsync(CancellationToken cancellationToken)
    {
        var result = await _sshDocker.ListContainersAsync(OperationTimeout, cancellationToken).ConfigureAwait(true);
        _containers.Clear();
        foreach (var row in result.Containers)
        {
            _containers.Add(row);
        }

        return result.FormatWarnings();
    }
}
