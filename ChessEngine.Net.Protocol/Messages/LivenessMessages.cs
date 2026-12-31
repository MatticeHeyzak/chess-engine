using ChessEngine.Game.Records;

namespace ChessEngine.Net.Protocol.Messages;

/// <summary>Connection status of a player.</summary>
public enum PresenceState
{
    Connected,
    Reconnecting,
    GraceExpired
}

/// <summary>Tells a player about the opponent's connection.</summary>
public sealed record Presence(Seat Seat, PresenceState State, long GraceLeftMs) : ITransientMessage;

/// <summary>Sent by the host to measure delay; also reports the last measurement for display.</summary>
public sealed record Ping(long Id, int? LastRoundTripMs) : ITransientMessage;

/// <summary>The client's immediate answer to a ping.</summary>
public sealed record Pong(long Id) : ITransientMessage;

/// <summary>A UDP broadcast announcing a waiting LAN game.</summary>
public sealed record LanBeacon(int ProtocolVersion, string HostName, int Port);
