using System.Windows;
using ScriptReloader.Models;
using ScriptReloader.Services;
using ScriptReloader.Ui;

namespace ScriptReloader;

public partial class MainWindow
{
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var sessionStatus = SessionConnectionStore.TryLoad(_connection, out var sessionError);
        if (sessionStatus == SessionLoadStatus.Loaded)
        {
            ApplyConnectionToForm();
            RememberConnectionCheckBox.IsChecked = true;
            _ = AutoConnectFromSavedSessionAsync();
            return;
        }

        ApplyDefaultsToConnection();
        ApplyConnectionToForm();
        RememberConnectionCheckBox.IsChecked = false;
        SetStatus(SessionLoadMessages.DisconnectedPrompt(sessionStatus, sessionError));
    }

    private void OnClosedHandler(object? sender, EventArgs e)
    {
        if (RememberConnectionCheckBox.IsChecked == true)
        {
            if (TrySyncConnectionFromFormForSave())
            {
                SessionConnectionStore.Save(_connection);
            }
        }
        else
        {
            SessionConnectionStore.Clear();
        }

        CancelAndDisposeOperationCts();
        _sshDocker.Dispose();
    }

    private void RememberConnectionCheckBox_OnUnchecked(object sender, RoutedEventArgs e)
    {
        SessionConnectionStore.Clear();
    }

    private void ApplyDefaultsToConnection()
    {
        _connection.Host = _defaults.Host;
        _connection.Port = _defaults.Port > 0 ? _defaults.Port : 22;
        _connection.Username = _defaults.Username;
        _connection.Password = _defaults.Password ?? "";
        _connection.Remember = false;
    }

    private void ApplyConnectionToForm()
    {
        HostBox.Text = _connection.Host;
        PortBox.Text = _connection.Port.ToString();
        UserBox.Text = _connection.Username;
        PasswordBox.Password = _connection.Password;
    }

    /// <returns>False when port text is invalid; caller should skip persisting the session.</returns>
    private bool TrySyncConnectionFromFormForSave()
    {
        return _connection.TryReadFromFormForSave(
            HostBox.Text,
            PortBox.Text,
            UserBox.Text,
            PasswordBox.Password,
            _defaults.Password,
            RememberConnectionCheckBox.IsChecked == true,
            out _);
    }

    private bool TryPrepareConnection(bool useDialog, out string? error)
    {
        if (!_connection.TryReadFromForm(
                HostBox.Text,
                PortBox.Text,
                UserBox.Text,
                PasswordBox.Password,
                _defaults.Password,
                RememberConnectionCheckBox.IsChecked == true,
                out error,
                out var usingConfiguredPassword))
        {
            if (useDialog && error is not null)
            {
                MessageBox.Show(this, error, "Connect", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return false;
        }

        if (usingConfiguredPassword)
        {
            SetStatus("Using password from configuration (user secrets or environment).");
        }

        return true;
    }

    private async Task AutoConnectFromSavedSessionAsync()
    {
        await Task.Yield();

        if (!TryPrepareConnection(useDialog: false, out _))
        {
            SetStatus("Disconnected. Saved connection needs host, user, and password. Enter missing values and Connect.");
            return;
        }

        await RunConnectFlowAsync().ConfigureAwait(true);
    }

    private async void ConnectButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (!TryPrepareConnection(useDialog: true, out _))
        {
            return;
        }

        await RunConnectFlowAsync().ConfigureAwait(true);
    }

    private async Task RunConnectFlowAsync()
    {
        var outcome = await RunUiOperationAsync(
                "Connecting...",
                async token =>
                {
                    await Task.Run(
                            () => _sshDocker.Connect(
                                _connection.Host,
                                _connection.Port,
                                _connection.Username,
                                _connection.Password,
                                OperationTimeout),
                            token)
                        .ConfigureAwait(true);

                    SetStatus("Connected. Loading containers...");
                    var listWarning = await RefreshContainersAsync(token).ConfigureAwait(true);
                    SetStatus(ContainerListResult.AppendWarningToStatus(
                        $"Connected to {_connection.Host}:{_connection.Port}. {_containers.Count} container(s).",
                        listWarning));

                    if (_connection.Remember)
                    {
                        SessionConnectionStore.Save(_connection);
                    }
                },
                "SSH connect",
                "Connection failed.")
            .ConfigureAwait(true);

        if (outcome == UiOperationOutcome.Failed)
        {
            try
            {
                _sshDocker.Disconnect();
            }
            catch
            {
                // ignore cleanup errors
            }
        }
    }

    private void DisconnectButton_OnClick(object sender, RoutedEventArgs e)
    {
        CancelAndDisposeOperationCts();
        _sshDocker.Disconnect();
        _containers.Clear();
        SetStatus("Disconnected.");
        SetBusy(false);
    }
}
