using System.Text.Json.Serialization;

namespace ChessEngine.Game.Records;

/// <summary>Initial time plus increment. A null time control means the game is untimed.</summary>
public sealed record TimeControl(int InitialSeconds, int IncrementSeconds)
{
    public const int MinInitialSeconds = 1;
    public const int MaxInitialSeconds = 10_800;
    public const int MaxIncrementSeconds = 180;
    private const int SecondsPerMinute = 60;

    [JsonIgnore]
    public TimeSpan Initial => TimeSpan.FromSeconds(InitialSeconds);

    [JsonIgnore]
    public TimeSpan Increment => TimeSpan.FromSeconds(IncrementSeconds);

    [JsonIgnore]
    public bool IsValid =>
        InitialSeconds is >= MinInitialSeconds and <= MaxInitialSeconds
        && IncrementSeconds is >= 0 and <= MaxIncrementSeconds;

    [JsonIgnore]
    public string Label => InitialSeconds % SecondsPerMinute == 0
        ? $"{InitialSeconds / SecondsPerMinute}+{IncrementSeconds}"
        : $"{InitialSeconds}s+{IncrementSeconds}";
}

public sealed record TimeControlPreset(string Label, TimeControl? Control)
{
    public static IReadOnlyList<TimeControlPreset> All { get; } =
    [
        new("Untimed", null),
        new("1+0", new TimeControl(60, 0)),
        new("3+2", new TimeControl(180, 2)),
        new("5+0", new TimeControl(300, 0)),
        new("10+0", new TimeControl(600, 0)),
        new("15+10", new TimeControl(900, 10))
    ];
}
