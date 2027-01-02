using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Ui.Online.Client;

/// <summary>Plain-language explanations of a refusal, each with a next step.</summary>
internal static class RejectText
{
    public static string For(Reject reject) => reject.Reason switch
    {
        RejectReason.InvalidToken => "Invite not found. Ask your friend to create a new one.",
        RejectReason.GameFull => "Game is full. Ask your friend to create a new one.",
        RejectReason.SessionExpired => "That game is no longer available.",
        RejectReason.UnsupportedVersion when reject.ProtocolVersion > ProtocolLimits.Version
            => "Your version is older, please update",
        RejectReason.UnsupportedVersion => "Your friend's version is older. Ask them to update.",
        _ => "The host refused the connection. Please try again."
    };
}
