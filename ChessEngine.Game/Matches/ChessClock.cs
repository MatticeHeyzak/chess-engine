using ChessEngine.Game.Records;

namespace ChessEngine.Game.Matches;

/// <summary>
/// Monotonic chess clock. It also measures time per move in untimed games, so records will always have it.
/// </summary>
public sealed class ChessClock(TimeControl? control, TimeProvider time)
{
    /// <summary>Limits how much a slow or dishonest connection can gain from lag compensation.</summary>
    public static readonly TimeSpan MaxLagCompensation = TimeSpan.FromSeconds(1);

    private readonly TimeSpan[] _remaining = [InitialOf(control), InitialOf(control)];
    private TimeSpan _banked;
    private long? _runningSince;

    public Seat Active { get; private set; }

    private TimeSpan Elapsed
        => _banked + (_runningSince is { } since ? time.GetElapsedTime(since) : TimeSpan.Zero);

    public void Start(Seat seat)
    {
        Active = seat;
        _banked = TimeSpan.Zero;
        _runningSince = time.GetTimestamp();
    }

    public void Pause()
    {
        _banked = Elapsed;
        _runningSince = null;
    }

    public void Resume() => _runningSince ??= time.GetTimestamp();

    public TimeSpan? Remaining(Seat seat)
    {
        if (control is null)
            return null;

        var spent = seat == Active ? Elapsed : TimeSpan.Zero;
        return NotNegative(_remaining[(int)seat] - spent);
    }

    public ClockTimes? Read()
        => control is null ? null : new ClockTimes(Milliseconds(Seat.White), Milliseconds(Seat.Black));

    public bool HasFlagged(TimeSpan lag)
        => control is not null && SpentAfter(lag) >= _remaining[(int)Active];

    /// <summary>Charges the mover, adds the increment and starts the opponent's time.</summary>
    public TimeSpan CompleteTurn(TimeSpan lag)
    {
        var spent = SpentAfter(lag);
        if (control is not null)
            _remaining[(int)Active] += control.Increment - spent;

        Start(Active.Opposite());
        return spent;
    }

    public void Flag()
    {
        _remaining[(int)Active] = TimeSpan.Zero;
        _banked = TimeSpan.Zero;
        _runningSince = null;
    }

    public void Rewind(ClockTimes? times, Seat active)
    {
        _remaining[(int)Seat.White] = times is null ? InitialOf(control) : TimeSpan.FromMilliseconds(times.W);
        _remaining[(int)Seat.Black] = times is null ? InitialOf(control) : TimeSpan.FromMilliseconds(times.B);
        Start(active);
    }

    private TimeSpan SpentAfter(TimeSpan lag)
    {
        var compensation = TimeSpan.FromTicks(Math.Clamp(lag.Ticks, 0, MaxLagCompensation.Ticks));
        return NotNegative(Elapsed - compensation);
    }

    private long Milliseconds(Seat seat) => (long)(Remaining(seat) ?? TimeSpan.Zero).TotalMilliseconds;

    private static TimeSpan InitialOf(TimeControl? control) => control?.Initial ?? TimeSpan.Zero;

    private static TimeSpan NotNegative(TimeSpan value) => value < TimeSpan.Zero ? TimeSpan.Zero : value;
}
