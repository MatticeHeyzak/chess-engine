namespace ChessEngine.Game.Records;

/// <summary>Remaining time of both sides in milliseconds.</summary>
public sealed record ClockTimes(long W, long B);

/// <summary>One played move, stored as UCI text so saved games do not depend on engine internals.</summary>
public sealed record MoveRecord
{
    public required int Ply { get; init; }
    public required string Uci { get; init; }
    public required ulong HashAfter { get; init; }
    public ClockTimes? ClockAfterMs { get; init; }
    public required long SpentMs { get; init; }
    public required long TUtcMs { get; init; }
}
