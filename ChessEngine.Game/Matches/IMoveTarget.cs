using ChessEngine.Core.BoardState;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Matches;

/// <summary>Why a submitted move was not accepted.</summary>
public enum MoveRejection
{
    None,
    NotRunning,
    NotYourTurn,
    WrongPly,
    IllegalMove,
    OutOfTime
}

public interface IMoveTarget
{
    /// <summary>For readign only; moves must go through <see cref="Submit"/>.</summary>
    Board Board { get; }

    int NextPly { get; }

    bool IsAcceptingMoves(Seat seat);

    MoveRejection Submit(Seat seat, int ply, string uci, TimeSpan lag = default);
}
