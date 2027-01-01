using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Security;

namespace ChessEngine.Server.Rooms;

/// <summary>Decides who may take a seat, keeping the security rules in one place.</summary>
internal sealed class JoinPolicy(RoomState room, RoomSecrets secrets)
{
    private const int GuestSeatsWithHost = 1;
    private const int GuestSeatsHeadless = 2;

    public bool IsHost(Hello hello)
        => room.Settings.HasLocalHost && Secrets.Matches(hello.HostKey, secrets.HostKey);

    public RejectReason? Check(Hello hello, bool requiresToken)
    {
        if (IsHost(hello))
            return room.Roster.Slots.Any(slot => slot.IsHost) ? RejectReason.GameFull : null;

        if (requiresToken && !Secrets.Matches(hello.Token, secrets.InviteToken))
            return RejectReason.InvalidToken;

        return HasFreeGuestSeat() ? null : RejectReason.GameFull;
    }

    public Seat SeatFor(bool isHost)
    {
        if (isHost)
            return room.Settings.HostSeat;

        if (room.Settings.HasLocalHost)
            return room.Settings.HostSeat.Opposite();

        return room.Roster.Slots.Count == 0
            ? room.Settings.HostSeat
            : room.Roster.Slots[0].Seat.Opposite();
    }

    private bool HasFreeGuestSeat()
    {
        var capacity = room.Settings.HasLocalHost ? GuestSeatsWithHost : GuestSeatsHeadless;
        var guests = room.Roster.Slots.Count(slot => !slot.IsHost);
        return room.Lobby.Phase != LobbyPhase.InGame && guests < capacity;
    }
}
