using System.Collections.ObjectModel;
using System.Windows;
using ScriptReloader.Models;
using ScriptReloader.Services;

namespace ScriptReloader;

public partial class MainWindow : Window
{
    private enum UiOperationOutcome
    {
        Success,
        Canceled,
        Failed,
    }

    private readonly SshOptions _defaults;
    private readonly ConnectionDraft _connection = new();
    private readonly SshDockerService _sshDocker = new();
    private readonly ObservableCollection<ContainerInfo> _containers = new();
    private CancellationTokenSource? _operationCts;
    private bool _isBusy;

    public MainWindow(SshOptions defaults)
    {
        _defaults = defaults;
        InitializeComponent();
        ContainersGrid.ItemsSource = _containers;
        Loaded += OnLoaded;
        Closed += OnClosedHandler;
        ContainersGrid.SelectionChanged += (_, _) => UpdateActionButtons();
    }

    private void SetStatus(string message)
    {
        StatusText.Text = message;
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        var connected = _sshDocker.IsConnected;
        ConnectButton.IsEnabled = !busy && !connected;
        DisconnectButton.IsEnabled = !busy && connected;
        RefreshButton.IsEnabled = !busy && connected;
        RestartAllRunningButton.IsEnabled = !busy && connected;
        HostBox.IsEnabled = !busy && !connected;
        PortBox.IsEnabled = !busy && !connected;
        UserBox.IsEnabled = !busy && !connected;
        PasswordBox.IsEnabled = !busy && !connected;
        UpdateActionButtons();
    }

    private void UpdateActionButtons()
    {
        var hasSelection = ContainersGrid.SelectedItems.Count > 0;
        var canAct = _sshDocker.IsConnected && hasSelection && !_isBusy;
        StopButton.IsEnabled = canAct;
        StartButton.IsEnabled = canAct;
        RestartButton.IsEnabled = canAct;
    }

    private TimeSpan OperationTimeout =>
        TimeSpan.FromSeconds(Math.Clamp(_defaults.CommandTimeoutSeconds, 5, 600));

    private void BeginOperation()
    {
        _operationCts?.Cancel();
        _operationCts?.Dispose();
        _operationCts = new CancellationTokenSource();
    }

    private void CancelAndDisposeOperationCts()
    {
        _operationCts?.Cancel();
        _operationCts?.Dispose();
        _operationCts = null;
    }

    private async Task<UiOperationOutcome> RunUiOperationAsync(
        string busyStatus,
        Func<CancellationToken, Task> work,
        string? errorDialogTitle = null,
        string? failedStatus = null)
    {
        BeginOperation();
        var token = _operationCts!.Token;
        try
        {
            SetBusy(true);
            SetStatus(busyStatus);
            await work(token).ConfigureAwait(true);
            return UiOperationOutcome.Success;
        }
        catch (OperationCanceledException)
        {
            SetStatus("Canceled.");
            return UiOperationOutcome.Canceled;
        }
        catch (Exception ex)
        {
            if (errorDialogTitle is not null)
            {
                MessageBox.Show(this, ex.Message, errorDialogTitle, MessageBoxButton.OK, MessageBoxImage.Error);
            }

            if (failedStatus is not null)
            {
                SetStatus(failedStatus);
            }

            return UiOperationOutcome.Failed;
        }
        finally
        {
            SetBusy(false);
        }
    }
}
