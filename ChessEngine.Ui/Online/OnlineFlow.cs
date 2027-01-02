using ChessEngine.Net.Protocol.Invites;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Transport;
using ChessEngine.Server;
using ChessEngine.Ui.Online.Client;
using ChessEngine.Ui.Play;
using ChessEngine.Ui.Updates;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Online;

/// <summary>Creates, joins and leaves online sessions and keeps the screen in step with them.</summary>
public sealed class OnlineFlow(GameSession session, Table table, UserSettings settings, OnlineServices services)
    : IUpdatable, IAsyncDisposable
{
    private readonly ILogger _logger = services.Loggers.CreateLogger<OnlineFlow>();
    private CancellationTokenSource? _creation;
    private Task<GameServer>? _creating;
    private OnlineGame? _shownGame;
    private LanDiscovery? _discovery;
    private Task _closing = Task.CompletedTask;

    public OnlineClient? Client { get; private set; }
    public HostingSession? Hosting { get; private set; }
    public bool IsCreating => _creating is not null;
    public string? Error { get; private set; }
    public IReadOnlyList<LanHost> LanHosts => _discovery?.Hosts ?? [];

    public void OpenMenu() => Open(Screen.MultiplayerMenu);

    public void OpenHost() => Open(Screen.HostLobby);

    public void OpenJoin() => Open(Screen.JoinLobby);

    public void CreateGame(HostSetup setup, string name)
    {
        Leave();
        _creation = new CancellationTokenSource();
        var options = new ServerOptions(setup.ToRoomSettings(), Sanitize(name));
        var token = _creation.Token;

        _creating = Task.Run(() => GameServer.StartAsync(options, services.Loggers, services.Time, token));
    }

    public void Join(string input, string name)
    {
        Leave();
        if (!JoinTargetParser.TryParse(input, out var target, out var error))
        {
            Error = error;
            return;
        }

        Connect(target, new ClientIdentity(Sanitize(name), settings.PlayerId));
    }

    public void StartGame() => _ = Hosting?.Server.StartGameAsync(CancellationToken.None);

    public void ResolveAbsence(AbsenceDecision decision) => Hosting?.Server.ResolveAbsence(decision);

    public void Leave()
    {
        CancelCreation();
        Error = null;
        if (Client is null && Hosting is null)
            return;

        // A guest leaving the lobby says so, which frees the seat at once.
        if (Hosting is null && Client?.Game is null)
            Client?.SendResign();

        _closing = CloseAsync(_closing, Client, Hosting);
        Client = null;
        Hosting = null;
        _shownGame = null;
    }

    public void Update()
    {
        UpdateDiscovery();
        CompleteCreation();
        Client?.Update();
        ShowNewGame();
        FollowConnection();
        HandleFailedJoin();
    }

    public async ValueTask DisposeAsync()
    {
        Leave();
        StopDiscovery();
        await _closing;
    }

    private void Open(Screen screen)
    {
        Error = null;
        session.Show(screen);
    }

    private string Sanitize(string name) => Hello.IsValidName(name.Trim()) ? name.Trim() : settings.DisplayName;

    private void Connect(JoinTarget target, ClientIdentity identity)
    {
        var clientSession = new ClientSession(
            target, identity, services.Connections, services.Time,
            services.Loggers.CreateLogger<ClientSession>());

        Client = new OnlineClient(clientSession, services.Time, services.Loggers.CreateLogger<OnlineClient>());
        Client.Start();
    }

    private void CompleteCreation()
    {
        if (_creating is not { IsCompleted: true } creating)
            return;

        _creating = null;
        _creation?.Dispose();
        _creation = null;

        if (creating.IsCompletedSuccessfully)
            BeginHosting(creating.Result);
        else
            ReportCreationFailure(creating.Exception?.InnerException);
    }

    private void BeginHosting(GameServer server)
    {
        Hosting = new HostingSession(
            server, services.CreateTunnel, services.Loggers.CreateLogger<HostingSession>());
        Hosting.OpenTunnel();

        Connect(Hosting.LocalTarget, new ClientIdentity(server.HostName, settings.PlayerId, server.HostKey));
    }

    private void ReportCreationFailure(Exception? failure)
    {
        _logger.LogError(failure, "The game could not be created.");
        Error = failure switch
        {
            HostingException => failure.Message,
            FormatException => "The starting position is not valid. Choose another one.",
            _ => "The game could not be created. Please try again."
        };
    }

    private void CancelCreation()
    {
        if (_creating is null)
            return;

        _creation?.Cancel();
        _closing = DiscardAsync(_closing, _creating);
        _creating = null;
        _creation = null;
    }

    private void ShowNewGame()
    {
        if (Client?.Game is not { } game || game == _shownGame)
            return;

        _shownGame = game;
        table.Show(new OnlineLiveGame(game));
        session.Show(Screen.Playing);
    }

    private void FollowConnection()
    {
        if (Client is null || table.Game is not { IsOnline: true, Result: null })
            return;

        var isDown = Client.Connection == ConnectionState.Reconnecting;

        if (isDown && session.Screen == Screen.Playing)
            session.Show(Screen.Reconnecting);
        else if (!isDown && session.Screen == Screen.Reconnecting)
            session.Show(Screen.Playing);
    }

    private void HandleFailedJoin()
    {
        if (Client is not { Error: { } error, Game: null })
            return;

        Leave();
        Error = error;
    }

    private void UpdateDiscovery()
    {
        var isWanted = session.Screen == Screen.JoinLobby && Client is null;

        if (isWanted && _discovery is null)
        {
            _discovery = new LanDiscovery(services.Time, services.Loggers.CreateLogger<LanDiscovery>());
            _discovery.Start();
        }
        else if (!isWanted)
        {
            StopDiscovery();
        }
    }

    private void StopDiscovery()
    {
        if (_discovery is null)
            return;

        _closing = Task.WhenAll(_closing, _discovery.DisposeAsync().AsTask());
        _discovery = null;
    }

    private async Task CloseAsync(Task previous, OnlineClient? client, HostingSession? hosting)
    {
        await previous;
        try
        {
            // The server closes first, so the guest is told the game was abandoned.
            if (hosting is not null)
                await Task.Run(async () => await hosting.DisposeAsync());

            if (client is not null)
                await client.DisposeAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Closing the online session failed.");
        }
    }

    private async Task DiscardAsync(Task previous, Task<GameServer> creating)
    {
        await previous;
        try
        {
            var server = await creating;
            await server.DisposeAsync();
        }
        catch (Exception exception)
        {
            _logger.LogInformation("A cancelled game ended with: {Reason}", exception.Message);
        }
    }
}
