using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Transport;
using ChessEngine.Ui.Online.Client;
using ChessEngine.Ui.Updates;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Online;

/// <summary>Everything the screens need to know about the online session, updated on the main thread.</summary>
public sealed class OnlineClient(ClientSession session, TimeProvider time, ILogger<OnlineClient> logger)
    : IUpdatable, IAsyncDisposable
{
    private long _presenceReceivedAt;
    private Presence? _presence;

    public event Action? Started;
    public event Action? Finished;

    public ConnectionState Connection { get; private set; } = ConnectionState.Idle;
    public int Attempt { get; private set; }
    public int? PingMs { get; private set; }
    public string? Error { get; private set; }
    public string? Notice { get; private set; }
    public bool IsHost { get; private set; }
    public LobbyUpdate? Lobby { get; private set; }
    public OnlineGame? Game { get; private set; }
    public OfferTracker Offers { get; } = new();

    public PresenceState OpponentState => _presence?.State ?? PresenceState.Connected;

    public TimeSpan OpponentGraceLeft
    {
        get
        {
            var left = TimeSpan.FromMilliseconds(_presence?.GraceLeftMs ?? 0)
                       - time.GetElapsedTime(_presenceReceivedAt);
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public void Start() => session.Start();

    public void Update()
    {
        while (session.Events.TryRead(out var clientEvent))
            ApplySafely(clientEvent);
    }

    public void SetReady(bool isReady) => session.Send(new LobbyReady(isReady));

    /// <summary>Resigns a game, or leaves the lobby.</summary>
    public void SendResign() => session.Send(new Resign());

    public void Propose(OfferKind kind)
    {
        if (Game is null)
            return;

        Notice = null;
        Offers.Proposed(kind);
        session.Send(new Offer(kind, OfferAction.Offer, Game.MySeat));
    }

    public void Answer(bool accept)
    {
        if (Game is null || Offers.Incoming is not { } offer)
            return;

        var action = accept ? OfferAction.Accept : OfferAction.Decline;
        session.Send(new Offer(offer.Kind, action, Game.MySeat));
        Offers.Answered();
    }

    public ValueTask DisposeAsync() => session.DisposeAsync();

    private void ApplySafely(ClientEvent clientEvent)
    {
        var wasOver = Game?.Result is not null;
        try
        {
            Apply(clientEvent);
        }
        catch (Exception exception) when (exception is InvalidDataException or FormatException)
        {
            logger.LogError(exception, "The host sent a game that cannot be replayed.");
            Error = "The host sent invalid game data. Leave and create a new game.";
        }

        if (!wasOver && Game?.Result is not null)
            Finished?.Invoke();
    }

    private void Apply(ClientEvent clientEvent)
    {
        switch (clientEvent)
        {
            case MessageReceived received:
                Apply(received.Message);
                break;
            case StateChanged changed:
                ApplyState(changed);
                break;
            case Welcomed welcomed:
                IsHost = welcomed.IsHost;
                break;
            case RoundTripMeasured measured:
                PingMs = measured.Milliseconds;
                break;
            case SessionFailed failed:
                Error = failed.Message;
                Game?.Abandon();
                break;
        }
    }

    private void Apply(IMessage message)
    {
        switch (message)
        {
            case LobbyUpdate lobby:
                Lobby = lobby;
                break;
            case GameStart start:
                StartGame(start.Record, start.YourSeat);
                break;
            case Snapshot snapshot:
                Restore(snapshot);
                break;
            case MoveApplied move when Game is not null:
                Game.Apply(move);
                Offers.Moved(move.Turn.Opposite(), Game.MySeat);
                break;
            case MoveRejected rejected:
                Game?.Reject(rejected);
                break;
            case ClockSync sync:
                Game?.Synchronize(sync);
                break;
            case GameEnded ended:
                Game?.End(ended);
                Offers.Clear();
                break;
            case Offer offer when Offers.Receive(offer):
                Notice = "Your offer was declined.";
                break;
            case Presence presence:
                ApplyPresence(presence);
                break;
        }
    }

    private void StartGame(GameRecord record, Seat seat)
    {
        Offers.Clear();
        Notice = null;
        Game = new OnlineGame(record, seat, session.Send, time);
        Started?.Invoke();
    }

    private void Restore(Snapshot snapshot)
    {
        if (Game is null || Game.ToRecord().Id != snapshot.Record.Id)
            StartGame(snapshot.Record, snapshot.YourSeat);

        Game!.LoadSnapshot(snapshot);
        Offers.Clear();
    }

    private void ApplyState(StateChanged changed)
    {
        Connection = changed.State;
        Attempt = changed.Attempt;

        if (Game is not null)
            Game.IsOnline = changed.State == ConnectionState.Connected;
    }

    private void ApplyPresence(Presence presence)
    {
        _presence = presence;
        _presenceReceivedAt = time.GetTimestamp();

        if (Game is { IsTimed: false })
            Game.IsPaused = presence.State != PresenceState.Connected;
    }
}
