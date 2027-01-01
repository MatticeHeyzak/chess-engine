using ChessEngine.Game.Matches;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Serialization;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Server.Rooms;

/// <summary>Validates and routes what joined players send.</summary>
internal sealed class MessageHandler(RoomState room, Heartbeat heartbeat, ILogger logger)
{
    private readonly OfferHandler _offers = new(room);

    public void Handle(PlayerSlot slot, string frame)
    {
        slot.LastHeardAt = room.Time.GetTimestamp();
        var decoded = slot.Session.Read(frame);

        if (decoded.IsSuccess)
        {
            Dispatch(slot, decoded.Message);
        }
        else if (decoded.Error != DecodeError.Duplicate)
        {
            logger.LogWarning("Closing a connection after a bad message: {Error}.", decoded.Error);
            slot.Link?.Close();
        }
    }

    private void Dispatch(PlayerSlot slot, IMessage message)
    {
        switch (message)
        {
            case Pong pong:
                heartbeat.Receive(slot, pong);
                break;
            case LobbyReady ready:
                slot.IsReady = ready.IsReady;
                room.RosterChanged();
                break;
            case MoveSubmit move:
                room.Game?.Submit(slot, move);
                break;
            case SnapshotRequest:
                room.Game?.SendSnapshot(slot);
                break;
            case Offer offer:
                _offers.Handle(slot, offer);
                break;
            case Resign:
                ResignOrLeave(slot);
                break;
            default:
                logger.LogWarning("Ignored an unexpected {Message}.", message.GetType().Name);
                break;
        }
    }

    private void ResignOrLeave(PlayerSlot slot)
    {
        if (room.Game is { } game)
        {
            if (game.Match.Phase is MatchPhase.Running or MatchPhase.Paused)
                game.Match.Resign(slot.Seat);
            return;
        }

        if (slot.IsHost)
            return;

        room.Roster.Remove(slot);
        slot.Link?.Close();
        room.RosterChanged();
    }
}
