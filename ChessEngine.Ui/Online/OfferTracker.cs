using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Ui.Online;

/// <summary>Which offers are waiting for an answer, for the in-game banners.</summary>
public sealed class OfferTracker
{
    public Offer? Incoming { get; private set; }
    public OfferKind? Outgoing { get; private set; }

    public void Proposed(OfferKind kind) => Outgoing = kind;

    public void Answered() => Incoming = null;

    public bool Receive(Offer offer)
    {
        if (offer.Action == OfferAction.Offer)
        {
            Incoming = offer;
            return false;
        }

        var isDeclined = offer.Action == OfferAction.Decline && Outgoing == offer.Kind;
        Outgoing = null;
        return isDeclined;
    }

    /// <summary>Mirrors the host: a move declines a draw and voids a takeback request.</summary>
    public void Moved(Seat mover, Seat mySeat)
    {
        if (Incoming?.Kind == OfferKind.Takeback || (Incoming?.Kind == OfferKind.Draw && mover == mySeat))
            Incoming = null;

        if (Outgoing == OfferKind.Takeback || (Outgoing == OfferKind.Draw && mover != mySeat))
            Outgoing = null;
    }

    public void Clear()
    {
        Incoming = null;
        Outgoing = null;
    }
}
