using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Server.Networking;

namespace ChessEngine.Server.Rooms;

/// <summary>The secrets of one session.</summary>
internal record RoomSecrets(string InviteToken, string HostKey)
{
    public override string ToString() => nameof(RoomSecrets);
}

/// <summary>Something for the room loop to handle.</summary>
internal abstract record RoomEvent;

/// <summary>A client sent its greeting.</summary>
internal sealed record JoinRequested(
    ClientLink Link, Hello Hello, bool RequiresToken, TaskCompletionSource<bool> Accepted) : RoomEvent;

/// <summary>A joined client sent a frame.</summary>
internal sealed record FrameReceived(ClientLink Link, string Frame) : RoomEvent;

/// <summary>A joined client's connection ended.</summary>
internal sealed record LinkClosed(ClientLink Link) : RoomEvent;

/// <summary>Time passed.</summary>
internal sealed record Ticked : RoomEvent;

/// <summary>The host pressed Start.</summary>
internal sealed record StartRequested(TaskCompletionSource<bool> Started) : RoomEvent;

/// <summary>The host declined about an absent player.</summary>
internal sealed record AbsenceResolved(AbsenceDecision Decision) : RoomEvent;

/// <summary>The server is closing.</summary>
internal sealed record ShutdownRequested : RoomEvent;
