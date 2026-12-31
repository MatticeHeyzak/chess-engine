namespace ChessEngine.Net.Protocol.Messages;

/// <summary>The first message of every connection; identifies and authorizes the client</summary>
public sealed record Hello(
    string DisplayName,
    string PlayerId,
    string? Token,
    string? HostKey,
    string? ResumeToken,
    long LastAck) : ITransientMessage
{
    public bool IsValid()
        => IsValidName(DisplayName)
           && PlayerId.Length is > 0 and <= ProtocolLimits.MaxIdLength
           && IsShortOrAbsent(Token)
           && IsShortOrAbsent(HostKey)
           && IsShortOrAbsent(ResumeToken)
           && LastAck >= 0;

    public static bool IsValidName(string name)
        => !string.IsNullOrWhiteSpace(name)
           && name.Length <= ProtocolLimits.MaxNameLength
           && !name.Any(char.IsControl);

    // Keeps secrets out of logs
    public override string ToString() => nameof(Hello);

    private static bool IsShortOrAbsent(string? value) => value is null || value.Length <= ProtocolLimits.MaxIdLength;
}

/// <summary>Accepts a client and tells it how to resume later.</summary>
public sealed record Welcome(string ResumeToken, bool IsHost, long LastReceivedSeq) : ITransientMessage
{
    public override string ToString() => nameof(Welcome);
}

/// <summary>Why the host refused a connection.</summary>
public enum RejectReason
{
    InvalidToken,
    GameFull,
    UnsupportedVersion,
    InvalidMessage,
    RateLimited,
    SessionExpired
}

/// <summary>Refuses a connection; readable by clients of any protocol version.</summary>
public sealed record Reject(RejectReason Reason, int ProtocolVersion) : ITransientMessage;
