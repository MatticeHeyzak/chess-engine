using ChessEngine.Game.Matches;
using ChessEngine.Game.Players;
using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Server.Rooms;

/// <summary>Connects the authoritative match to the two players' messages.</summary>
internal sealed class ActiveGame
{
    private static readonly TimeSpan ClockSyncInterval = TimeSpan.FromSeconds(1);

    private readonly Roster _roster;
    private readonly OfferDesk _offers;
    private readonly TimeProvider _time;
    private readonly RemotePlayerController[] _controllers = [new(Seat.White), new(Seat.Black)];
    private long _clocksSentAt;

    public ActiveGame(Roster roster, OfferDesk offers, RoomSettings settings, TimeProvider time)
    {
        _roster = roster;
        _offers = offers;
        _time = time;
        Match = new GameMatch(CreateRecord(settings), time);
        Subscribe();
    }

    public GameMatch Match { get; }
    public bool IsOver => Match.Phase == MatchPhase.Ended;

    public void Begin()
    {
        var record = Match.ToRecord();
        foreach (var slot in _roster.Slots)
            slot.Send(new GameStart(record, slot.Seat));

        Match.Start();
        SyncClocks();
    }

    public void Submit(PlayerSlot slot, MoveSubmit move)
    {
        var controller = _controllers[(int)slot.Seat];
        controller.Receive(new RemoteMove(move.Ply, move.Uci, slot.Lag));
        controller.Update(Match);
    }

    public void SendSnapshot(PlayerSlot slot)
        => slot.Send(new Snapshot(
            Match.ToRecord(), slot.Seat, Match.Clocks, Match.Turn, Match.Phase == MatchPhase.Paused));

    public void Tick()
    {
        if (Match.Phase != MatchPhase.Running || Match.CheckFlag(_roster.At(Match.Turn).Lag))
            return;

        if (_time.GetElapsedTime(_clocksSentAt) >= ClockSyncInterval)
            SyncClocks();
    }

    private void SyncClocks()
    {
        _clocksSentAt = _time.GetTimestamp();
        if (Match.Clocks is { } clocks)
            _roster.Broadcast(new ClockSync(clocks, Match.Turn, Match.Phase == MatchPhase.Running, UtcNowMs()));
    }

    private void Subscribe()
    {
        Match.MoveApplied += OnMoveApplied;
        Match.Ended += result => _roster.Broadcast(new GameEnded(result, Match.Clocks));
        Match.Rewound += OnRewound;

        foreach (var controller in _controllers)
        {
            controller.Rejected += (move, reason)
                => _roster.At(controller.Seat).Send(new MoveRejected(move.Ply, move.Uci, reason));
        }
    }

    private void OnMoveApplied(MoveRecord move)
    {
        _offers.OnMove(Match.Turn.Opposite());
        _roster.Broadcast(new MoveApplied(
            move.Ply, move.Uci, move.HashAfter, move.ClockAfterMs, Match.Turn, move.SpentMs, move.TUtcMs));
    }

    private void OnRewound()
    {
        foreach (var slot in _roster.Slots)
            SendSnapshot(slot);
    }

    private GameRecord CreateRecord(RoomSettings settings)
        => GameRecord.Create(
            settings.StartFen, Describe(Seat.White), Describe(Seat.Black), settings.TimeControl, _time.GetUtcNow());

    private PlayerInfo Describe(Seat seat)
    {
        var slot = _roster.At(seat);
        var kind = slot.IsHost ? PlayerKind.Human : PlayerKind.Remote;
        return new PlayerInfo(slot.Name, kind, slot.PlayerId);
    }

    private long UtcNowMs() => _time.GetUtcNow().ToUnixTimeMilliseconds();
}
