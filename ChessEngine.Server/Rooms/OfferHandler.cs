using ChessEngine.Game.Matches;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Server.Rooms;

/// <summary>Check that an offer makes sense right now and carries it out once agreed.</summary>
internal sealed class OfferHandler(RoomState room)
{
    public void Handle(PlayerSlot sender, Offer received)
    {
        var offer = received with { From = sender.Seat };
        if (room.Game is not { } game || !IsTimely(game, offer))
            return;

        switch (room.Offers.Receive(offer))
        {
            case OfferEffect.Forward:
                room.Roster.OpponentOf(sender)?.Send(offer);
                break;
            case OfferEffect.Execute:
                Execute(game, sender, offer.Kind);
                break;
        }
    }

    private static bool IsTimely(ActiveGame game, Offer offer)
    {
        if (offer.Kind == OfferKind.Rematch)
            return game.IsOver;

        if (game.Match.Phase != MatchPhase.Running)
            return false;

        var isNewTakeback = offer is { Kind: OfferKind.Takeback, Action: OfferAction.Offer };
        var movesNeeded = offer.From == game.Match.Turn ? 2 : 1;
        return !isNewTakeback || game.Match.PlayedMoves.Count >= movesNeeded;
    }

    private void Execute(ActiveGame game, PlayerSlot acceptor, OfferKind kind)
    {
        switch (kind)
        {
            case OfferKind.Draw:
                game.Match.AgreeDraw();
                break;
            case OfferKind.Takeback:
                game.Match.TryTakeback(room.Roster.OpponentOf(acceptor)!.Seat);
                break;
            default:
                room.StartRematch();
                break;
        }
    }
}
