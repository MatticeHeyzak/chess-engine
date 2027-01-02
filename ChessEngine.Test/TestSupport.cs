using ChessEngine.Core.BoardState;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Test;

/// <summary>A clock that only moves when a test says so.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _ticks;

    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(_ticks);

    public void Advance(TimeSpan duration) => _ticks += duration.Ticks;
}

/// <summary>Short ways to set up and play matches in tests.</summary>
internal static class TestMatch
{
    public static GameMatch Start(
        string fen = Fen.StartPosition, TimeControl? control = null, TimeProvider? time = null)
    {
        var white = new PlayerInfo("Ann", PlayerKind.Human, "a");
        var black = new PlayerInfo("Bob", PlayerKind.Remote, "b");
        var record = GameRecord.Create(fen, white, black, control, DateTimeOffset.UnixEpoch);

        var match = new GameMatch(record, time ?? new ManualTimeProvider());
        match.Start();
        return match;
    }

    public static void Play(this GameMatch match, params string[] moves)
    {
        foreach (var uci in moves)
            Assert.Equal(MoveRejection.None, match.Submit(match.Turn, match.NextPly, uci));
    }
}
