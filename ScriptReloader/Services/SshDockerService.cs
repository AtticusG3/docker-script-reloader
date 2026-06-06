using System.Text;
using System.Text.Json;
using Renci.SshNet;
using ScriptReloader.Models;

namespace ScriptReloader.Services;

public sealed class SshDockerService : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private SshClient? _client;

    public bool IsConnected => _client is { IsConnected: true };

    public void Connect(string host, int port, string username, string password, TimeSpan connectionTimeout)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentNullException.ThrowIfNull(password);

        Disconnect();

        var auth = new PasswordAuthenticationMethod(username, password);
        var connectionInfo = new ConnectionInfo(host, port, username, auth)
        {
            Timeout = connectionTimeout,
        };

        var client = new SshClient(connectionInfo);
        client.Connect();
        _client = client;
    }

    public void Disconnect()
    {
        if (_client is null)
        {
            return;
        }

        if (_client.IsConnected)
        {
            _client.Disconnect();
        }

        _client.Dispose();
        _client = null;
    }

    public async Task<ContainerListResult> ListContainersAsync(
        TimeSpan commandTimeout,
        CancellationToken cancellationToken = default)
    {
        const string remoteCommand = "docker ps -a --format '{{json .}}'";
        var result = await RunDockerCommandAsync(remoteCommand, commandTimeout, cancellationToken).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                BuildDockerErrorMessage("docker ps", result));
        }

        var list = new List<ContainerInfo>();
        var parseFailures = 0;
        var skippedWithoutLifecycleTarget = 0;
        foreach (var line in result.StdOut.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var row = JsonSerializer.Deserialize<ContainerInfo>(line, AppJsonOptions.Read);
                if (row is null)
                {
                    continue;
                }

                if (row.CanRunLifecycle)
                {
                    list.Add(row);
                }
                else
                {
                    skippedWithoutLifecycleTarget++;
                }
            }
            catch (JsonException)
            {
                parseFailures++;
            }
        }

        var trimmedOut = result.StdOut.Trim();
        if (list.Count == 0 && !string.IsNullOrEmpty(trimmedOut))
        {
            var sample = trimmedOut.Split('\n')[0];
            if (sample.Length > 240)
            {
                sample = sample[..240] + "...";
            }

            var hint = new StringBuilder();
            hint.Append("docker ps returned output but no rows could be parsed.");
            if (parseFailures > 0)
            {
                hint.Append(" JSON parse failures: ");
                hint.Append(parseFailures);
                hint.Append('.');
            }

            if (skippedWithoutLifecycleTarget > 0)
            {
                hint.Append(" Rows without id/name: ");
                hint.Append(skippedWithoutLifecycleTarget);
                hint.Append('.');
            }

            hint.Append(" First line: ");
            hint.Append(sample);
            if (!string.IsNullOrWhiteSpace(result.StdErr))
            {
                hint.Append(" stderr: ");
                hint.Append(result.StdErr.Trim());
            }

            throw new InvalidOperationException(hint.ToString());
        }

        return new ContainerListResult(list, parseFailures, skippedWithoutLifecycleTarget);
    }

    public Task RestartContainersAsync(
        IReadOnlyList<string> containerIdsOrNames,
        TimeSpan commandTimeout,
        CancellationToken cancellationToken = default)
    {
        return RunContainerLifecycleAsync("restart", containerIdsOrNames, useStopTimeout: true, commandTimeout, cancellationToken);
    }

    /// <summary>
    /// Restarts every running container using quoted batch restart after listing ids with <c>docker ps -q</c>.
    /// No-op when nothing is running.
    /// </summary>
    public async Task RestartAllRunningContainersAsync(
        TimeSpan commandTimeout,
        CancellationToken cancellationToken = default)
    {
        const string listCommand = "docker ps -q";
        var listResult = await RunDockerCommandAsync(listCommand, commandTimeout, cancellationToken).ConfigureAwait(false);
        if (listResult.ExitCode != 0)
        {
            throw new InvalidOperationException(
                BuildDockerErrorMessage("docker ps -q", listResult));
        }

        var runningIds = listResult.StdOut
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        if (runningIds.Count == 0)
        {
            return;
        }

        await RestartContainersAsync(runningIds, commandTimeout, cancellationToken).ConfigureAwait(false);
    }

    public Task StopContainersAsync(
        IReadOnlyList<string> containerIdsOrNames,
        TimeSpan commandTimeout,
        CancellationToken cancellationToken = default)
    {
        return RunContainerLifecycleAsync("stop", containerIdsOrNames, useStopTimeout: true, commandTimeout, cancellationToken);
    }

    public Task StartContainersAsync(
        IReadOnlyList<string> containerIdsOrNames,
        TimeSpan commandTimeout,
        CancellationToken cancellationToken = default)
    {
        return RunContainerLifecycleAsync("start", containerIdsOrNames, useStopTimeout: false, commandTimeout, cancellationToken);
    }

    private async Task RunContainerLifecycleAsync(
        string dockerVerb,
        IReadOnlyList<string> containerIdsOrNames,
        bool useStopTimeout,
        TimeSpan commandTimeout,
        CancellationToken cancellationToken)
    {
        var args = DockerShellQuoting.BuildQuotedContainerArgs(containerIdsOrNames);
        var timeoutFlag = useStopTimeout ? " --time 10" : "";
        var remoteCommand = $"docker {dockerVerb}{timeoutFlag} {args}";
        var result = await RunDockerCommandAsync(remoteCommand, commandTimeout, cancellationToken).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                BuildDockerErrorMessage($"docker {dockerVerb}", result));
        }
    }

    private async Task<DockerCommandResult> RunDockerCommandAsync(
        string remoteCommand,
        TimeSpan commandTimeout,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await Task.Run(
                () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (_client is null || !_client.IsConnected)
                    {
                        throw new InvalidOperationException("Not connected. Connect before running Docker commands.");
                    }

                    using var cmd = _client.CreateCommand(remoteCommand);
                    cmd.CommandTimeout = commandTimeout;
                    var asyncResult = cmd.BeginExecute();
                    var waitHandles = new[] { asyncResult.AsyncWaitHandle, cancellationToken.WaitHandle };
                    var index = WaitHandle.WaitAny(waitHandles, commandTimeout);
                    if (index == WaitHandle.WaitTimeout)
                    {
                        throw new TimeoutException($"SSH command timed out after {commandTimeout.TotalSeconds}s.");
                    }

                    if (index == 1)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                    }

                    cmd.EndExecute(asyncResult);
                    var stdout = cmd.Result ?? "";
                    var stderr = cmd.Error ?? "";
                    return new DockerCommandResult(cmd.ExitStatus ?? -1, stdout, stderr);
                },
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private static string BuildDockerErrorMessage(string label, DockerCommandResult result)
    {
        var sb = new StringBuilder();
        sb.Append(label);
        sb.Append(" failed (exit ");
        sb.Append(result.ExitCode);
        sb.Append(").");
        if (!string.IsNullOrWhiteSpace(result.StdErr))
        {
            sb.Append(' ');
            sb.Append(result.StdErr.Trim());
        }
        else if (!string.IsNullOrWhiteSpace(result.StdOut))
        {
            sb.Append(' ');
            sb.Append(result.StdOut.Trim());
        }

        return sb.ToString();
    }

    public void Dispose()
    {
        Disconnect();
        _gate.Dispose();
    }
}
