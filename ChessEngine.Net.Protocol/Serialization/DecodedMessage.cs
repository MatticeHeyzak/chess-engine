using System.Diagnostics.CodeAnalysis;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Net.Protocol.Serialization;

/// <summary>Why a frame was not turned into a message.</summary>
public enum DecodeError
{
    None,
    TooLarge,
    Malformed,
    UnsupportedVersion,
    UnknownType,
    Invalid,
    Duplicate
}

/// <summary>The result of reading one frame; bad input is an expected case, not an exception.</summary>
public readonly record struct DecodedMessage(IMessage? Message, long Seq, long Ack, DecodeError Error)
{
    [MemberNotNullWhen(true, nameof(Message))]
    public bool IsSuccess => Error == DecodeError.None && Message is not null;

    public static DecodedMessage Failed(DecodeError error) => new(null, 0, 0, error);
}
