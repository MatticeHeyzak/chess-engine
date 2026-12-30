using ChessEngine.Core.Main;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Players;

/// <summary>Carries the move picked on the board to the game.</summary>
public sealed class LocalHumanController(Seat seat) : IPlayerController
{
    private Move _chosen = Move.Null;

    public Seat Seat => seat;

    public void Choose(Move move) => _chosen = move;

    public void Update(IMoveTarget target)
    {
        if (_chosen.IsNull)
            return;

        var move = _chosen;
        _chosen = Move.Null;

        if (target.IsAcceptingMoves(seat))
            target.Submit(seat, target.NextPly, move.ToString());
    }

    public void Dispose() => _chosen = Move.Null;
}
