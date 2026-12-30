using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Matches;

/// <summary>Lifecycle of a match.</summary>
public enum MatchPhase
{
    NotStarted,
    Running,
    Paused,
    Ended
}

/// <summary>
/// The authoritative state of one game and the only way to change it.
/// Not thread-safe: exactly one thread owns each instance.
/// </summary>
public sealed class GameMatch(GameRecord header, TimeProvider time) : IMoveTarget
{
    private readonly ChessClock _clock = new(header.TimeControl, time);
    private readonly List<MoveRecord> _records = [];
    private BoardTimeline _timeline = new(header.StartFen);

    public event Action<MoveRecord>? MoveApplied;
    public event Action<GameResult>? Ended;
    public event Action? Rewound;

    public MatchPhase Phase { get; private set; } = MatchPhase.NotStarted;
    public GameResult? Result { get; private set; }
    public Board Board => _timeline.Board;
    public IReadOnlyList<PlayedMove> PlayedMoves => _timeline.Moves;
    public Seat Turn => Board.Turn();
    public int NextPly => _records.Count + 1;
    public ClockTimes? Clocks => _clock.Read();

    public TimeSpan? Remaining(Seat seat) => _clock.Remaining(seat);

    public GameRecord ToRecord() => header with { Moves = [.. _records], Result = Result };

    public bool IsAcceptingMoves(Seat seat) => Phase == MatchPhase.Running && Turn == seat;

    public void Start()
    {
        Require(MatchPhase.NotStarted);
        Phase = MatchPhase.Running;
        _clock.Start(Turn);
        AdjudicatePosition();
    }

    public MoveRejection Submit(Seat seat, int ply, string uci, TimeSpan lag = default)
    {
        var rejection = CheckTurn(seat, ply);
        if (rejection != MoveRejection.None)
            return rejection;

        if (!UciNotation.TryFindLegalMove(Board, uci, out var move))
            return MoveRejection.IllegalMove;

        if (CheckFlag(lag))
            return MoveRejection.OutOfTime;

        Apply(move, lag);
        AdjudicatePosition();
        return MoveRejection.None;
    }

    /// <summary>Ends the game if the side to move has run out of time.</summary>
    public bool CheckFlag(TimeSpan lag = default)
    {
        if (Phase != MatchPhase.Running || !_clock.HasFlagged(lag))
            return false;

        var flagged = Turn;
        _clock.Flag();
        Finish(Adjudicator.JudgeTimeout(Board, flagged));
        return true;
    }

    public void Pause()
    {
        Require(MatchPhase.Running);
        _clock.Pause();
        Phase = MatchPhase.Paused;
    }

    public void Resume()
    {
        Require(MatchPhase.Paused);
        _clock.Resume();
        Phase = MatchPhase.Running;
    }

    public void Resign(Seat seat) => Finish(Adjudicator.Win(seat.Opposite(), GameEndReason.Resignation));

    public void AgreeDraw() => Finish(Adjudicator.Draw(GameEndReason.Agreement));

    public void ClaimWin(Seat winner) => Finish(Adjudicator.Win(winner, GameEndReason.DisconnectClaim));

    public void Abort() => Finish(new Verdict(GameOutcome.Undecided, GameEndReason.Aborted));

    public void Abandon() => Finish(new Verdict(GameOutcome.Undecided, GameEndReason.Abandoned));

    /// <summary>Undoes the requester's latest move, along with any reply to it.</summary>
    public bool TryTakeback(Seat requester)
    {
        var plies = requester == Turn ? 2 : 1;
        if (Phase != MatchPhase.Running || _records.Count < plies)
            return false;

        Rewind(_records.Count - plies);
        return true;
    }

    private void Rewind(int plyCount)
    {
        _records.RemoveRange(plyCount, _records.Count - plyCount);
        _timeline = BoardTimeline.Replay(header.StartFen, _records);
        _clock.Rewind(_records.LastOrDefault()?.ClockAfterMs, Turn);
        Rewound?.Invoke();
    }

    private MoveRejection CheckTurn(Seat seat, int ply)
    {
        if (Phase != MatchPhase.Running)
            return MoveRejection.NotRunning;

        if (seat != Turn)
            return MoveRejection.NotYourTurn;

        return ply == NextPly ? MoveRejection.None : MoveRejection.WrongPly;
    }

    private void Apply(Move move, TimeSpan lag)
    {
        var ply = NextPly;
        _timeline.Apply(move);
        var spent = _clock.CompleteTurn(lag);

        var record = new MoveRecord
        {
            Ply = ply,
            Uci = move.ToString(),
            HashAfter = Board.Hash,
            ClockAfterMs = _clock.Read(),
            SpentMs = (long)spent.TotalMilliseconds,
            TUtcMs = time.GetUtcNow().ToUnixTimeMilliseconds()
        };

        _records.Add(record);
        MoveApplied?.Invoke(record);
    }

    private void AdjudicatePosition()
    {
        if (Adjudicator.Judge(Board) is { } verdict)
            Finish(verdict);
    }

    private void Finish(Verdict verdict)
    {
        if (Phase is not (MatchPhase.Running or MatchPhase.Paused))
            throw new InvalidOperationException($"A match cannot end while it is {Phase}.");

        _clock.Pause();
        Phase = MatchPhase.Ended;
        Result = new GameResult(verdict.Outcome, verdict.Reason, _records.Count);
        Ended?.Invoke(Result);
    }

    private void Require(MatchPhase expected)
    {
        if (Phase != expected)
            throw new InvalidOperationException($"The match is {Phase}, but must be {expected}.");
    }
}
