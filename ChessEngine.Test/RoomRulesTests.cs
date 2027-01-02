using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Server.Rooms;

namespace ChessEngine.Test;

public class RoomRulesTests
{
    [Fact]
    public void GameCannotStartUntilTheGuestIsReady()
    {
        var lobby = new LobbyStateMachine();

        lobby.RosterChanged(playerCount: 2, everyGuestIsReady: false);

        Assert.Throws<InvalidOperationException>(lobby.StartGame);
    }

    [Fact]
    public void OfferCannotBeAcceptedByItsAuthor()
    {
        var desk = new OfferDesk();
        desk.Receive(new Offer(OfferKind.Draw, OfferAction.Offer, Seat.White));

        var effect = desk.Receive(new Offer(OfferKind.Draw, OfferAction.Accept, Seat.White));

        Assert.Equal(OfferEffect.Ignore, effect);
    }

    [Fact]
    public void MovingDeclinesADrawOffer()
    {
        var desk = new OfferDesk();
        desk.Receive(new Offer(OfferKind.Draw, OfferAction.Offer, Seat.White));

        desk.OnMove(Seat.Black);
        var effect = desk.Receive(new Offer(OfferKind.Draw, OfferAction.Accept, Seat.Black));

        Assert.Equal(OfferEffect.Ignore, effect);
    }
}
