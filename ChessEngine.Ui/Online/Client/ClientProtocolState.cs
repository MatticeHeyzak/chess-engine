using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Serialization;

namespace ChessEngine.Ui.Online.Client;

/// <summary>Handshake and delivery state that survives reconnects.</summary>
internal sealed class ClientProtocolState(ClientIdentity identity, string? inviteToken)
{
    private MessageSession _session = new(ProtocolLimits.MaxHostMessageBytes);
    private string? _resumeToken;
    private volatile bool _isWelcomed;

    public bool IsWelcomed => _isWelcomed;
    public bool HasSeenGame { get; set; }

    public string Greet()
    {
        _isWelcomed = false;
        return _session.Write(new Hello(
            identity.DisplayName, identity.PlayerId, inviteToken,
            identity.HostKey, _resumeToken, _session.LastReceived));
    }

    public string Write(IMessage message) => _session.Write(message);

    public DecodedMessage Read(string frame) => _session.Read(frame);

    /// <summary></summary>
    public IReadOnlyList<string> Accept(Welcome welcome)
    {
        _resumeToken = welcome.ResumeToken;
        _session.Acknowledge(welcome.LastReceivedSeq);
        _isWelcomed = true;
        return _session.PendingFrames();
    }

    public void Disconnected() => _isWelcomed = false;

    /// <summary>Before a game starts, an expired seat can simply be joined again.</summary>
    public bool TryForgetSession()
    {
        if (HasSeenGame || _resumeToken is null)
            return false;

        _resumeToken = null;
        _session = new MessageSession(ProtocolLimits.MaxHostMessageBytes);
        return true;
    }
}
