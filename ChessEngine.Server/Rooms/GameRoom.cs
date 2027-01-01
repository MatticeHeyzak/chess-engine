using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Server.Rooms;

/// <summary>The single loop that owns all session state, which removes the need for locks</summary>
internal sealed class GameRoom
{
    private static readonly TimeSpan TickPeriod = TimeSpan.FromMilliseconds(100);

    public readonly Channel<RoomEvent> _events =
        Channel.CreateUnbounded<RoomEvent>(new UnboundedChannelOptions { SingleReader = true });

    private readonly RoomState _state;
    private readonly Heartbeat _heartbeat;
    private readonly AbsenceMonitor _absence;
    private readonly AdmissionDesk _admission;
    private readonly MessageHandler _messages;
    private readonly ILogger _logger;
    private volatile bool _isWaitingForOpponent = true;
    private bool _isShutDown;

    public GameRoom(RoomSettings settings, RoomSecrets secrets, TimeProvider time, ILogger logger)
    {
        _logger = logger;
        _state = new RoomState(settings, time);
        _heartbeat = new Heartbeat(time);
        _absence = new AbsenceMonitor(_state, logger);
        _admission = new AdmissionDesk(_state, new JoinPolicy(_state, secrets), _absence, logger);
        _messages = new MessageHandler(_state, _heartbeat, logger);
    }

    public bool IsWaitingForOpponent => _isWaitingForOpponent;

    public void Post(RoomEvent roomEvent)
    {
        if (!_events.Writer.TryWrite(roomEvent))
            Decline(roomEvent);
    }

    public async Task RunAsync()
    {
        await foreach (var roomEvent in _events.Reader.ReadAllAsync())
        {
            if (_isShutDown)
                Decline(roomEvent);
            else
                HandleSafely(roomEvent);
        }
    }

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TickPeriod, _state.Time);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
                Post(new Ticked());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("The room timer stopped.");
        }
    }

    private void HandleSafely(RoomEvent roomEvent)
    {
        try
        {
            Handle(roomEvent);
            _isWaitingForOpponent = _state.Lobby.Phase == LobbyPhase.WaitingForOpponent;
        }
        catch (Exception exception)
        {
            // One faulty event must not freeze the game for both players.
            _logger.LogError(exception, "Failed to handle {Event}.", roomEvent.GetType().Name);
            Decline(roomEvent);
        }
    }

    private void Handle(RoomEvent roomEvent)
    {
        switch (roomEvent)
        {
            case JoinRequested join:
                join.Accepted.TrySetResult(_admission.Admit(join));
                break;
            case FrameReceived received when _state.Roster.Find(received.Link) is { } slot:
                _messages.Handle(slot, received.Frame);
                break;
            case LinkClosed closed when _state.Roster.Find(closed.Link) is { } slot:
                _absence.PlayerLeft(slot);
                break;
            case Ticked:
                Tick();
                break;
            case StartRequested start:
                start.Started.TrySetResult(_state.TryStartGame());
                break;
            case AbsenceResolved resolved:
                _absence.Resolve(resolved.Decision);
                break;
            case ShutdownRequested:
                ShutDown();
                break;
        }
    }

    private void Tick()
    {
        _heartbeat.Tick(_state.Roster);
        _absence.Tick();
        _state.Game?.Tick();
    }

    private void ShutDown()
    {
        if (_state.Game is { IsOver: false } game)
            game.Match.Abandon();

        foreach (var slot in _state.Roster.Slots)
            slot.Link?.Close();

        _isShutDown = true;
        _events.Writer.TryComplete();
    }

    // Answers anyone still waiting, so nothing hangs.
    private static void Decline(RoomEvent roomEvent)
    {
        if (roomEvent is JoinRequested join)
            join.Accepted.TrySetResult(false);

        if (roomEvent is StartRequested start)
            start.Started.TrySetResult(false);
    }
}
