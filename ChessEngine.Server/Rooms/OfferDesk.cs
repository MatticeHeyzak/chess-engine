using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Server.Rooms;

/// <summary>What the room should do with an offer message.</summary>
public enum OfferEffect
{
    Ignore,
    Forward,
    Execute
}

/// <summary>Tracks a single open offer, so nothing can be accepted that was never proposed.</summary>
public sealed class OfferDesk
{
    private Offer? _pending;

    public OfferEffect Receive(Offer offer)
    {
        var answersPending = _pending is not null && _pending.Kind == offer.Kind && _pending.From != offer.From;

        switch (offer.Action)
        {
            // Two players offering the same thing have agreed.
            case OfferAction.Offer when !answersPending:
                _pending = offer;
                return OfferEffect.Forward;
            case OfferAction.Offer or OfferAction.Accept when answersPending:
                _pending = null;
                return OfferEffect.Execute;
            case OfferAction.Decline when answersPending:
                _pending = null;
                return OfferEffect.Forward;
            default:
                return OfferEffect.Ignore;
        }
    }

    /// <summary>Moving declines a draw offer and voids any takeback request.</summary>
    public void OnMove(Seat mover)
    {
        var isDeclinedDraw = _pending?.Kind == OfferKind.Draw && _pending.From != mover;
        if (isDeclinedDraw || _pending?.Kind == OfferKind.Takeback)
            _pending = null;
    }

    public void Clear() => _pending = null;
}
