using ChessEngine.Core.BoardState;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Ui.Online;

/// <summary>
/// This machine's view of the host's match. It shows our own move immediately
/// and takes it back if the host disagrees. Main thread only.
/// </summary>
public sealed class OnlineGame : IMoveTarget
{
    private readonly Action<IMessage> _send;
    private readonly TimeProvider _time;
    private readonly List<MoveRecord> _moves = [];
    private GameRecord _header;
    private BoardTimeline _timeline;
    private string? _pendingUci;
    private ClockTimes? _clocks;
    private long _clocksReceivedAt;
    private Seat _clockTurn;
    private bool _isClockRunning;

    public OnlineGame(GameRecord record, Seat mySeat, Action<IMessage> send, TimeProvider time)
    {
        _send = send;
        _time = time;
        MySeat = mySeat;
        Load(record);
    }

    public Seat MySeat { get; private set; }
    public GameResult? Result { get; private set; }
    public bool IsPaused { get; set; }
    public bool IsOnline { get; set; } = true;
    public bool IsMovePending => _pendingUci is not null;
    public bool IsTimed => _header.TimeControl is not null;
    public Board Board => _timeline.Board;
    public IReadOnlyList<ChessEngine.Game.Matches.PlayedMove> PlayedMoves => _timeline.Moves;
    public Seat Turn => Board.Turn();
    public int NextPly => _moves.Count + 1;

    public GameRecord ToRecord() => _header with { Moves = [.. _moves], Result = Result };

    public bool IsAcceptingMoves(Seat seat)
        => seat == MySeat && Turn == seat && Result is null && IsOnline && !IsPaused && !IsMovePending;

    public MoveRejection Submit(Seat seat, int ply, string uci, TimeSpan lag = default)
    {
        if (!IsAcceptingMoves(seat))
            return MoveRejection.NotYourTurn;

        if (ply != NextPly)
            return MoveRejection.WrongPly;

        if (!TryPlay(uci))
            return MoveRejection.IllegalMove;

        _pendingUci = uci;
        _send(new MoveSubmit(ply, uci));
        return MoveRejection.None;
    }

    public TimeSpan? Remaining(Seat seat)
    {
        if (_clocks is null)
            return null;

        var value = TimeSpan.FromMilliseconds(seat == Seat.White ? _clocks.W : _clocks.B);
        if (_isClockRunning && seat == _clockTurn && Result is null)
            value -= _time.GetElapsedTime(_clocksReceivedAt);

        return value > TimeSpan.Zero ? value : TimeSpan.Zero;
    }

    public void Apply(MoveApplied move)
    {
        if (move.Ply < NextPly)
            return;

        var wasPredicted = move.Ply == NextPly && move.Uci == _pendingUci;
        if (!wasPredicted)
            RollBack();

        _pendingUci = null;
        var isOnBoard = wasPredicted || (move.Ply == NextPly && TryPlay(move.Uci));

        if (!isOnBoard || Board.Hash != move.HashAfter)
        {
            _send(new SnapshotRequest());
            return;
        }

        Confirm(move);
    }

    public void Reject(MoveRejected rejected)
    {
        if (rejected.Uci != _pendingUci || rejected.Ply != NextPly)
            return;

        RollBack();
        _send(new SnapshotRequest());
    }

    public void Synchronize(ClockSync sync) => SetClocks(sync.Clocks, sync.Turn, sync.IsRunning);

    public void End(GameEnded ended)
    {
        RollBack();
        Result = ended.Result;
        SetClocks(ended.Clocks, Turn, isRunning: false);
    }

    /// <summary>Records that the host disappeared, so the game can still be saved.</summary>
    public void Abandon()
    {
        if (Result is not null)
            return;

        RollBack();
        Result = new GameResult(GameOutcome.Undecided, GameEndReason.Abandoned, _moves.Count);
    }

    public void LoadSnapshot(Snapshot snapshot)
    {
        MySeat = snapshot.YourSeat;
        Load(snapshot.Record);
        IsPaused = snapshot.IsPaused;
        SetClocks(snapshot.Clocks, snapshot.Turn, !snapshot.IsPaused && Result is null);
    }

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(_header), nameof(_timeline))]
    private void Load(GameRecord record)
    {
        _header = record;
        _moves.Clear();
        _moves.AddRange(record.Moves);
        _timeline = BoardTimeline.Replay(record, record.Moves.Count);
        _pendingUci = null;
        Result = record.Result;
        SetClocks(InitialClocks(record.TimeControl), Turn, isRunning: false);
    }

    private void Confirm(MoveApplied move)
    {
        _moves.Add(new MoveRecord
        {
            Ply = move.Ply,
            Uci = move.Uci,
            HashAfter = move.HashAfter,
            ClockAfterMs = move.Clocks,
            SpentMs = move.SpentMs,
            TUtcMs = move.ServerTimeUtcMs
        });

        SetClocks(move.Clocks, move.Turn, isRunning: true);
    }

    private bool TryPlay(string uci)
    {
        if (!UciNotation.TryFindLegalMove(Board, uci, out var move))
            return false;

        _timeline.Apply(move);
        return true;
    }

    private void RollBack()
    {
        if (_pendingUci is null)
            return;

        _pendingUci = null;
        _timeline = BoardTimeline.Replay(_header.StartFen, _moves);
    }

    private void SetClocks(ClockTimes? clocks, Seat turn, bool isRunning)
    {
        _clocks = clocks;
        _clockTurn = turn;
        _isClockRunning = isRunning;
        _clocksReceivedAt = _time.GetTimestamp();
    }

    private static ClockTimes? InitialClocks(TimeControl? control)
    {
        if (control is null)
            return null;

        var milliseconds = (long)control.Initial.TotalMilliseconds;
        return new ClockTimes(milliseconds, milliseconds);
    }
}
