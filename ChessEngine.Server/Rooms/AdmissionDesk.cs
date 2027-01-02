using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Serialization;
using ChessEngine.Server.Networking;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Server.Rooms;

/// <summary>Handles greetings: new player and returning ones.</summary>
internal sealed class AdmissionDesk(RoomState room, JoinPolicy policy, AbsenceMonitor absence, ILogger logger)
{
    public bool Admit(JoinRequested request)
        => request.Hello.ResumeToken is { } token ? Resume(request, token) : Join(request);

    private bool Join(JoinRequested request)
    {
        if (policy.Check(request.Hello, request.RequiresToken) is { } reason)
            return Refuse(request.Link, reason);

        var isHost = policy.IsHost(request.Hello);
        var slot = new PlayerSlot
        {
            Name = request.Hello.DisplayName,
            PlayerId = request.Hello.PlayerId,
            IsHost = isHost,
            Seat = policy.SeatFor(isHost)
        };

        room.Roster.Add(slot);
        Welcome(slot, request.Link);
        room.RosterChanged();
        logger.LogInformation("A player joined as {Seat}.", slot.Seat);
        return true;
    }

    private bool Resume(JoinRequested request, string resumeToken)
    {
        if (room.Roster.FindByResumeToken(resumeToken) is not { } slot)
            return Refuse(request.Link, RejectReason.SessionExpired);

        slot.Link?.Close();
        slot.Session.Acknowledge(request.Hello.LastAck);
        Welcome(slot, request.Link);

        // The match resumes first, so the snapshot does not report it as still paused.
        absence.PlayerReturned(slot);
        SendCurrentState(slot);
        return true;
    }

    private void Welcome(PlayerSlot slot, ClientLink link)
    {
        slot.Attack(link, room.Time.GetTimestamp());
        slot.Send(new Welcome(slot.ResumeToken, slot.IsHost, slot.Session.LastReceived));

        foreach (var frame in slot.Session.PendingFrames())
            link.Post(frame);
    }

    private void SendCurrentState(PlayerSlot slot)
    {
        if (room.Game is { } game)
            game.SendSnapshot(slot);
        else
            slot.Send(room.DescribeLobby());
    }

    private bool Refuse(ClientLink link, RejectReason reason)
    {
        link.Post(MessageCodec.Encode(new Reject(reason, ProtocolLimits.Version), 0, 0));
        logger.LogInformation("Refused a connection: {Reason}.", reason);
        return false;
    }
}
