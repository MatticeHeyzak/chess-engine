using ChessEngine.Net.Protocol.Invites;
using ChessEngine.Server;
using ChessEngine.Server.Discovery;
using ChessEngine.Ui.Tunnel;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Online;

/// <summary>Owns the in-process server and its tunnel, so closing the lobby cleans up both.</summary>
public sealed class HostingSession : IAsyncDisposable
{
    private readonly Func<ITunnelProcess> _createTunnel;
    private readonly ILogger<HostingSession> _logger;
    private readonly CancellationTokenSource _stop = new();

    private volatile HostingStatus _status;
    private ITunnelProcess? _tunnel;
    private Task _tunnelTask = Task.CompletedTask;
    private int _isDisposed;

    public HostingSession(GameServer server, Func<ITunnelProcess> createTunnel, ILogger<HostingSession> logger)
    {
        Server = server;
        _createTunnel = createTunnel;
        _logger = logger;

        string[] addresses = [.. LanAddresses.Find().Select(address => $"{address}:{server.LanPort}")];
        _status = new HostingStatus(HostingStage.Preparing, addresses);
    }

    public GameServer Server { get; }
    public HostingStatus Status => _status;
    public JoinTarget LocalTarget => new(Server.HostEndpoint, null);

    /// <summary>Opens the tunnel, or tries again after a failure.</summary>
    public void OpenTunnel()
    {
        if (!_tunnelTask.IsCompleted || _stop.IsCancellationRequested)
            return;

        Publish(HostingStage.Preparing);
        _tunnelTask = Task.Run(() => RunTunnelAsync(_stop.Token));
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 1)
            return;

        await _stop.CancelAsync();
        await _tunnelTask;
        await DisposeTunnelAsync();
        await Server.DisposeAsync();
        _stop.Dispose();
    }

    private async Task RunTunnelAsync(CancellationToken cancellationToken)
    {
        try
        {
            await DisposeTunnelAsync();
            _tunnel = _createTunnel();
            var url = await _tunnel.OpenAsync(Server.TunnelPort, new StatusProgress(Report), cancellationToken);
            PublishInvite(url);

            await _tunnel.Exited.WaitAsync(cancellationToken);
            Fail("The internet invite stopped working. Retry to get a new one.");
        }
        catch (TunnelException exception)
        {
            Fail(exception.Message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("Hosting was cancelled.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The tunnel failed unexpectedly.");
            Fail("The internet invite could not be created. LAN play still works.");
        }
    }

    private void PublishInvite(Uri url)
    {
        if (!InviteCode.TryCreate(InviteCode.SubdomainOf(url.Host), Server.InviteToken, out var invite))
        {
            Fail("Cloudflare returned an unexpected address. Please retry.");
            return;
        }

        _status = _status with { Stage = HostingStage.InviteReady, Invite = invite.ToShareText(), Error = null };
    }

    private void Report(TunnelProgress progress)
    {
        var stage = progress.Step == TunnelStep.Downloading ? HostingStage.Downloading : HostingStage.Connecting;
        _status = _status with { Stage = stage, DownloadPercent = progress.Percent };
    }

    private void Publish(HostingStage stage) => _status = _status with { Stage = stage, Invite = null, Error = null };

    private void Fail(string message)
        => _status = _status with { Stage = HostingStage.InternetUnavailable, Invite = null, Error = message };

    private async ValueTask DisposeTunnelAsync()
    {
        if (_tunnel is null)
            return;

        await _tunnel.DisposeAsync();
        _tunnel = null;
    }

    // Progress<T> would need a synchronization context, which a Raylib application does not have.
    private sealed class StatusProgress(Action<TunnelProgress> report) : IProgress<TunnelProgress>
    {
        public void Report(TunnelProgress value) => report(value);
    }
}
