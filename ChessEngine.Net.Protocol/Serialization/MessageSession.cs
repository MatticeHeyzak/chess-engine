using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Net.Protocol.Serialization;

/// <summary>
/// Delivery bookkeeping that outlives a single connection; numbering, duplicate removal and re-sending.
/// Owned by one thread or loop, so that frames are sent in the order they were numbered.
/// </summary>
public sealed class MessageSession(int maxInboundBytes)
{
    private const long Unsequenced = 0;
    private const int MaxUnacknowledged = 128;

    private readonly Queue<(long Sequence, IMessage Message)> _unacknowledged = new();
    private long _lastSent;

    public long LastReceived { get; private set; }

    public string Write(IMessage message)
    {
        var sequence = message is ITransientMessage ? Unsequenced : Remember(message);
        return MessageCodec.Encode(message, sequence, LastReceived);
    }

    public DecodedMessage Read(string frame)
    {
        var decoded = MessageCodec.Decode(frame, maxInboundBytes);
        if (!decoded.IsSuccess)
            return decoded;

        Acknowledge(decoded.Ack);
        if (decoded.Seq == Unsequenced)
            return decoded;

        if (decoded.Seq <= LastReceived)
            return DecodedMessage.Failed(DecodeError.Duplicate);

        LastReceived = decoded.Seq;
        return decoded;
    }

    public void Acknowledge(long sequence)
    {
        while (_unacknowledged.TryPeek(out var oldest) && oldest.Sequence <= sequence)
            _unacknowledged.Dequeue();
    }

    /// <summary>Frames the other side has not confirmed, to send again after reconnecting.</summary>
    public IReadOnlyList<string> PendingFrames()
        => [.. _unacknowledged.Select(item => MessageCodec.Encode(item.Message, item.Sequence, LastReceived))];

    private long Remember(IMessage message)
    {
        // A snapshot repairs anything dropped from a full backlog.
        if (_unacknowledged.Count == MaxUnacknowledged)
            _unacknowledged.Dequeue();

        _unacknowledged.Enqueue((++_lastSent, message));
        return _lastSent;
    }
}
