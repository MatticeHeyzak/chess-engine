namespace ChessEngine.Net.Protocol.Serialization;

/// <summary>Stops one connection from flooding the host.</summary>
public sealed class MessageRateLimiter(TimeProvider time, int maxPerSecond = ProtocolLimits.MaxMessagesPerSecond)
{
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(1);

    private long _windowStart = time.GetTimestamp();
    private int _count;

    public bool TryAcquire()
    {
        if (time.GetElapsedTime(_windowStart) >= Window)
        {
            _windowStart = time.GetTimestamp();
            _count = 0;
        }

        return ++_count <= maxPerSecond;
    }
}
