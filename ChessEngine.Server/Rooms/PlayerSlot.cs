using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Security;
using ChessEngine.Net.Protocol.Serialization;
using ChessEngine.Server.Networking;


namespace ChessEngine.Server.Rooms;

/// <summary>A player's place in the room, which survives reconnects.</summary>
internal sealed class PlayerSlot
{
    public required string Name { get; init; }
    public required string PlayerId { get; init; }
    public required bool IsHost { get; init; }
    public required Seat Seat { get; set; }

    public string ResumeToken { get; } = Secrets.NewSessionSecret();
    public MessageSession Session { get; } = new(ProtocolLimits.MaxClientMessageBytes);
    public ClientLink? Link { get; private set; }
    public bool IsReady { get; set; }

    public long LastHeardAt { get; set; }
    public long PingSentAt { get; set; }
    public long PingId { get; set; }
    public TimeSpan? RoundTrip { get; set; }
    public TimeSpan Lag => (RoundTrip ?? TimeSpan.Zero) / 2;

    public long? AbsentSince { get; set; }
    public long PresenceSentAt { get; set; }
    public bool IsGraceExpired { get; set; }

    /// <summary>Numbers and queues a message; reliable ones are kept while the player is away.</summary>
    public void Send(IMessage message)
    {
        var frame = Session.Write(message);
        Link?.Post(frame);
    }

    public void Attack(ClientLink link, long now)
    {
        Link = link;
        LastHeardAt = now;
        AbsentSince = null;
        IsGraceExpired = false;
    }

    public void Detach(long now)
    {
        Link = null;
        AbsentSince = now;
        PresenceSentAt = now;
    }
}
