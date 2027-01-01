using ChessEngine.Core.BoardState;
using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol;

namespace ChessEngine.Server;

/// <summary>What to do about a player who did not come back in time.</summary>
public enum AbsenceDecision
{
    Wait,
    Abort,
    ClaimWin
}

/// <summary>The rules the host chose for this session.</summary>
public sealed record RoomSettings
{
    public string StartFen { get; init; } = Fen.StartPosition;
    public TimeControl? TimeControl { get; init; }
    public Seat HostSeat { get; init; } = Seat.White;

    /// <summary>False for a headless server, where both players are guests.</summary>
    public bool HasLocalHost { get; init; }

    public TimeSpan GracePeriod { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>Null means the host is asked.</summary>
    public AbsenceDecision? OnGraceExpired { get; init; }
}

/// <summary>Everything needed to open a server.</summary>
public sealed record ServerOptions(RoomSettings Room, string HostName)
{
    public int LanPort { get; init; } = ProtocolLimits.DefaultLanPort;
}

/// <summary>A server starts failure with a message that can be shown to the player.</summary>
public sealed class HostingException(string message, Exception inner) : Exception(message, inner);
