namespace ChessEngine.Game.Records;

/// <summary>The complete, saveable description of a game, shared by bot games, online games and replay.</summary>
public sealed record GameRecord
{
    public const int CurrentSchema = 1;
    public const string StandardVariant = "standard";

    public required int Schema { get; init; }
    public required Guid Id { get; init; }
    public required string StartFen { get; init; }
    public required string Variant { get; init; }
    public required PlayerInfo White { get; init; }
    public required PlayerInfo Black { get; init; }
    public TimeControl? TimeControl { get; init; }
    public required DateTimeOffset StartedAtUtc { get; init; }
    public required IReadOnlyList<MoveRecord> Moves { get; init; }
    public GameResult? Result { get; init; }

    public static GameRecord Create(
        string startFen, PlayerInfo white, PlayerInfo black, TimeControl? timeControl, DateTimeOffset startedAtUtc)
        => new()
        {
            Schema = CurrentSchema,
            Id = Guid.NewGuid(),
            StartFen = startFen,
            Variant = StandardVariant,
            White = white,
            Black = black,
            TimeControl = timeControl,
            StartedAtUtc = startedAtUtc,
            Moves = []
        };
}
