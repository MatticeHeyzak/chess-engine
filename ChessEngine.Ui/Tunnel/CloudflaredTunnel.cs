using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using ChessEngine.Net.Protocol.Invites;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Tunnel;

/// <summary>Runs a Cloudflare Quick Tunnel, which needs no account.</summary>
public sealed partial class CloudflaredTunnel(CloudflaredInstaller installer, ILogger<CloudflaredTunnel> logger)
    : ITunnelProcess
{
    private const string ApiSubdomain = "api";
    private const string RegisteredMarker = "Registered tunnel connection";
    private const string ErrorMarker = " ERR ";
    private static readonly TimeSpan UrlTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RegistrationWait = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(3);

    private readonly TaskCompletionSource<Uri> _url = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _registered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _exited = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Process? _process;
    private KillOnCloseJob? _job;

    public Task Exited => _exited.Task;

    public async Task<Uri> OpenAsync(
        int localPort, IProgress<TunnelProgress> progress, CancellationToken cancellationToken)
    {
        var executable = await installer.EnsureInstalledAsync(progress, cancellationToken);
        progress.Report(new TunnelProgress(TunnelStep.Connecting, 0));
        Launch(executable, localPort);
        return await WaitForUrlAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_process is not null)
        {
            await StopAsync(_process);
            _process.Dispose();
        }

        _job?.Dispose();
    }

    private void Launch(string executable, int localPort)
    {
        var process = new Process { StartInfo = CreateStartInfo(executable, localPort), EnableRaisingEvents = true };
        process.Exited += (_, _) => OnExited();
        process.ErrorDataReceived += (_, line) => ReadLine(line.Data);

        try
        {
            _job = new KillOnCloseJob();
            process.Start();
            _process = process;
            _job.Assign(process);
            process.BeginErrorReadLine();
        }
        catch (Win32Exception exception)
        {
            logger.LogWarning(exception, "Starting cloudflared failed.");
            throw new TunnelException("The helper could not start. Your antivirus may be blocking it.", exception);
        }
    }

    private static ProcessStartInfo CreateStartInfo(string executable, int localPort)
    {
        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true
        };

        string[] arguments = ["tunnel", "--url", $"http://127.0.0.1:{localPort}", "--no-autoupdate"];
        foreach (var argument in arguments)
            info.ArgumentList.Add(argument);

        return info;
    }

    private async Task<Uri> WaitForUrlAsync(CancellationToken cancellationToken)
    {
        try
        {
            var url = await _url.Task.WaitAsync(UrlTimeout, cancellationToken);

            // The address is printed slightly before it works.
            await Task.WhenAny(_registered.Task, Task.Delay(RegistrationWait, cancellationToken));
            cancellationToken.ThrowIfCancellationRequested();
            return url;
        }
        catch (TimeoutException exception)
        {
            throw new TunnelException("Cloudflare did not answer. Check your firewall, then retry.", exception);
        }
    }

    private void ReadLine(string? line)
    {
        if (line is null)
            return;

        var match = TunnelUrlPattern().Match(line);
        if (match.Success && match.Groups["name"].Value != ApiSubdomain)
            _url.TrySetResult(new Uri(match.Value));

        if (line.Contains(RegisteredMarker, StringComparison.Ordinal))
            _registered.TrySetResult();

        if (line.Contains(ErrorMarker, StringComparison.Ordinal))
            logger.LogWarning("cloudflared: {Line}", line);
    }

    private void OnExited()
    {
        _exited.TrySetResult();
        _url.TrySetException(new TunnelException("The helper stopped unexpectedly. Please retry."));
    }

    private async Task StopAsync(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
            using var timeout = new CancellationTokenSource(ExitTimeout);
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (Exception exception) when (exception is InvalidOperationException
                                              or Win32Exception or OperationCanceledException)
        {
            // Closing the job object afterwards is the backstop.
            logger.LogInformation("cloudflared did not stop cleanly: {Reason}", exception.Message);
        }
    }

    [GeneratedRegex(@"https://(?<name>[a-z0-9-]+)" + @"\.trycloudflare\.com", RegexOptions.CultureInvariant)]
    private static partial Regex TunnelUrlPattern();
}
