namespace ChessEngine.Net.Protocol.Transport;

/// <summary>Exponential backoff settings for reconnecting</summary>
public sealed record ReconnectPolicy
{
    public TimeSpan InitialDelay { get; init; } = TimeSpan.FromMilliseconds(500);
    public TimeSpan MaxDelay { get; init; } = TimeSpan.FromSeconds(8);

    /// <summary>The default keeps trying for longer than the host's grace period.</summary>
    public int MaxAttempts { get; init; } = 20;

    public TimeSpan DelayBefore(int attempt)
    {
        var doubled = InitialDelay.TotalMilliseconds * Math.Pow(2, attempt - 1);
        return TimeSpan.FromMilliseconds(Math.Min(doubled, MaxDelay.TotalMilliseconds));
    }
}
