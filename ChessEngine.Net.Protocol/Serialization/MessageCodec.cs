using System.Text;
using System.Text.Json;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Net.Protocol.Serialization;

/// <summary>Converts messages to frames and back, validating everything that comes in.</summary>
public static class MessageCodec
{
    private const string RejectName = "reject";

    public static string Encode(IMessage message, long sequence, long acknowledged)
    {
        var name = MessageCatalog.NameOf(message.GetType());
        var payload = JsonSerializer.SerializeToElement(message, MessageCatalog.InfoFor(name)!);
        var envelope = new Envelope(ProtocolLimits.Version, name, sequence, acknowledged, payload);

        return JsonSerializer.Serialize(envelope, ProtocolJsonContext.Default.Envelope);
    }

    public static DecodedMessage Decode(string frame, int maxBytes)
    {
        if (Encoding.UTF8.GetByteCount(frame) > maxBytes)
            return DecodedMessage.Failed(DecodeError.TooLarge);

        try
        {
            return DecodeEnvelope(frame);
        }
        catch (JsonException)
        {
            return DecodedMessage.Failed(DecodeError.Malformed);
        }
    }

    private static DecodedMessage DecodeEnvelope(string frame)
    {
        var envelope = JsonSerializer.Deserialize(frame, ProtocolJsonContext.Default.Envelope);
        if (envelope is null)
            return DecodedMessage.Failed(DecodeError.Malformed);

        if (envelope.V != ProtocolLimits.Version && envelope.Type != RejectName)
            return DecodedMessage.Failed(DecodeError.UnsupportedVersion);

        if (envelope.Seq < 0 || envelope.Ack < 0)
            return DecodedMessage.Failed(DecodeError.Invalid);

        return DecodePayload(envelope);
    }

    private static DecodedMessage DecodePayload(Envelope envelope)
    {
        if (MessageCatalog.InfoFor(envelope.Type) is not { } info)
            return DecodedMessage.Failed(DecodeError.UnknownType);

        if (envelope.Payload.Deserialize(info) is not IMessage message)
            return DecodedMessage.Failed(DecodeError.Malformed);

        return message.IsValid()
            ? new DecodedMessage(message, envelope.Seq, envelope.Ack, DecodeError.None)
            : DecodedMessage.Failed(DecodeError.Invalid);
    }
}
