using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Test;

public class ChessClockTests
{
    private static readonly TimeControl OneMinutePlusTwo = new(60, 2);
    private readonly ManualTimeProvider _time = new();

    [Fact]
    public void MoverIsChargedAndReceivesTheIncrement()
    {
        var clock = StartClock();
        _time.Advance(TimeSpan.FromSeconds(10));

        clock.CompleteTurn(TimeSpan.Zero);

        Assert.Equal(TimeSpan.FromSeconds(52), clock.Remaining(Seat.White));
        Assert.Equal(TimeSpan.FromSeconds(60), clock.Remaining(Seat.Black));
    }

    [Theory]
    [InlineData(100, 9_900)]
    [InlineData(5_000, 9_000)]
    public void LagIsForgivenUpToTheCap(int lagMs, int expectedSpentMs)
    {
        var clock = StartClock();
        _time.Advance(TimeSpan.FromSeconds(10));

        var spent = clock.CompleteTurn(TimeSpan.FromMilliseconds(lagMs));

        Assert.Equal(TimeSpan.FromMilliseconds(expectedSpentMs), spent);
    }

    [Fact]
    public void PausedTimeIsNotCharged()
    {
        var clock = StartClock();
        clock.Pause();
        _time.Advance(TimeSpan.FromMinutes(5));
        clock.Resume();

        Assert.Equal(TimeSpan.FromSeconds(60), clock.Remaining(Seat.White));
    }

    [Fact]
    public void RunningOutOfTimeLosesTheGame()
    {
        var match = TestMatch.Start(control: OneMinutePlusTwo, time: _time);
        _time.Advance(TimeSpan.FromSeconds(61));

        var flagged = match.CheckFlag();

        Assert.True(flagged);
        Assert.Equal(GameOutcome.BlackWins, match.Result?.Outcome);
        Assert.Equal(0, match.Clocks?.W);
    }

    [Fact]
    public void TimeoutAgainstALoneKingIsADraw()
    {
        var match = TestMatch.Start("4k3/8/8/8/8/8/8/R3K3 w - - 0 1", OneMinutePlusTwo, _time);
        _time.Advance(TimeSpan.FromSeconds(61));

        match.CheckFlag();

        Assert.Equal(GameOutcome.Draw, match.Result?.Outcome);
    }

    [Fact]
    public void LateMoveIsRefused()
    {
        var match = TestMatch.Start(control: OneMinutePlusTwo, time: _time);
        _time.Advance(TimeSpan.FromSeconds(61));

        Assert.Equal(MoveRejection.OutOfTime, match.Submit(Seat.White, 1, "e2e4"));
    }

    [Fact]
    public void UntimedClockNeverFlags()
    {
        var clock = new ChessClock(null, _time);
        clock.Start(Seat.White);
        _time.Advance(TimeSpan.FromDays(1));

        Assert.False(clock.HasFlagged(TimeSpan.Zero));
        Assert.Null(clock.Read());
    }

    private ChessClock StartClock()
    {
        var clock = new ChessClock(OneMinutePlusTwo, _time);
        clock.Start(Seat.White);
        return clock;
    }
}
