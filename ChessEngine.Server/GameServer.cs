using System.Net;
using ChessEngine.Core.BoardState;
using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Security;
using ChessEngine.Server.Discovery;
using ChessEngine.Server.Networking;
using ChessEngine.Server.Rooms;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Server;

/// <summary>An embeddable game server for one match between two players.</summary>
public sealed class GameServer : IAsyncDisposable
{
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan SocketKeepAlive = TimeSpan.FromSeconds(30);

    private readonly ServerOptions _options;
    private readonly ILoggerFactory _loggers;
    private readonly TimeProvider _time;
    private readonly RoomSecrets _secrets = new(Secrets.NewInviteToken(), Secrets.NewSessionSecret());
    private readonly CancellationTokenSource _stop = new();
    private readonly GameRoom _room;

    private WebApplication? _app;
    private Task _background = Task.CompletedTask;
    private int _isDisposed;

    private GameServer(ServerOptions options, ILoggerFactory loggers, TimeProvider time)
    {
        _options = options;
        _loggers = loggers;
        _time = time;
        _room = new GameRoom(options.Room, _secrets, time, loggers.CreateLogger<GameRoom>());
    }

    public int LanPort { get; private set; }

    /// <summary>Loopback port for a tunnel; connections to it must present the invite token.</summary>
    public int TunnelPort { get; private set; }

    public string InviteToken => _secrets.InviteToken;
    public string HostKey => _secrets.HostKey;
    public string HostName => _options.HostName;
    public Uri HostEndpoint => new($"ws://{IPAddress.Loopback}:{LanPort}{ProtocolLimits.WebSocketPath}");

    public static async Task<GameServer> StartAsync(
        ServerOptions options, ILoggerFactory loggers, TimeProvider time, CancellationToken cancellationToken)
    {
        _ = Fen.Parse(options.Room.StartFen);

        var server = new GameServer(options, loggers, time);
        await server.ListenWithFallbackAsync(cancellationToken);
        server.RunBackgroundWork();
        return server;
    }

    public Task<bool> StartGameAsync(CancellationToken cancellationToken)
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _room.Post(new StartRequested(started));
        return started.Task.WaitAsync(cancellationToken);
    }

    public void ResolveAbsence(AbsenceDecision decision)
        => _room.Post(new AbsenceResolved(decision));

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 1)
            return;

        await _stop.CancelAsync();
        _room.Post(new ShutdownRequested());
        await _background;
        await StopListeningAsync();
        _stop.Dispose();
    }

    private async Task ListenOnAnyPortAsync(CancellationToken cancellationToken)
    {
        try
        {
            await ListenAsync(0, cancellationToken);
        }
        catch (IOException exception)
        {
            throw new HostingException("The game server could not start. Check your firewall.", exception);
        }
    }

    private async Task ListenWithFallbackAsync(CancellationToken cancellationToken)
    {
        try
        {
            await ListenAsync(_options.LanPort, cancellationToken);
        }
        catch (IOException exception)
        {
            _loggers.CreateLogger<GameServer>()
                .LogInformation("Port {Port} is busy: {Reason}", _options.LanPort, exception.Message);

            await ListenOnAnyPortAsync(cancellationToken);
        }
    }

    private async Task ListenAsync(int lanPort, CancellationToken cancellationToken)
    {
        ListenOptions? tunnel = null;
        ListenOptions? lan = null;
        var builder = CreateBuilder();
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.Listen(IPAddress.Loopback, 0, listen => tunnel = listen);
            kestrel.Listen(IPAddress.Any, lanPort, listen => lan = listen);
        });

        var app = builder.Build();
        MapWebSocket(app, context => context.Connection.LocalPort != lan!.IPEndPoint!.Port);
        await StartOrDisposeAsync(app, cancellationToken);

        _app = app;
        TunnelPort = tunnel!.IPEndPoint!.Port;
        LanPort = lan!.IPEndPoint!.Port;
    }

    private WebApplicationBuilder CreateBuilder()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(_loggers);
        return builder;
    }

    private void MapWebSocket(WebApplication app, Func<HttpContext, bool> needsToken)
    {
        var handler = new ClientConnectionHandler(
            _room, needsToken, _time, _loggers.CreateLogger<ClientConnectionHandler>());

        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = SocketKeepAlive });
        app.Map(ProtocolLimits.WebSocketPath, (RequestDelegate)handler.HandleAsync);
    }

    private static async Task StartOrDisposeAsync(WebApplication app, CancellationToken cancellationToken)
    {
        try
        {
            await app.StartAsync(cancellationToken);
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    private void RunBackgroundWork()
    {
        var beacon = new LanBeacon(ProtocolLimits.Version, _options.HostName, LanPort);
        var broadcaster = new LanBeaconBroadcaster(
            beacon, () => _room.IsWaitingForOpponent, _loggers.CreateLogger<LanBeaconBroadcaster>());

        _background = Task.WhenAll(_room.RunAsync(), _room.TickAsync(_stop.Token), broadcaster.RunAsync(_stop.Token));
    }

    private async Task StopListeningAsync()
    {
        if (_app is null)
            return;

        using var timeout = new CancellationTokenSource(StopTimeout);
        await _app.StopAsync(timeout.Token);
        await _app.DisposeAsync();
    }
}
