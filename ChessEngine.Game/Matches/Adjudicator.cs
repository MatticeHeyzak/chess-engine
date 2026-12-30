using System.Numerics;
using ChessEngine.Core.BoardState;
using ChessEngine.Core.MoveGen;
using ChessEngine.Core.Search;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Matches;

/// <summary>An outcome and its reason, before it is tied to a ply.</summary>
public readonly record struct Verdict(GameOutcome Outcome, GameEndReason Reason);

/// <summary>The rules that end a game, kept in one place for game mode.</summary>
public static class Adjudicator
{
    private const int RepetitionLimit = 3;
    private const int FiftyMoveHalfmoves = 100;

    public static Verdict? Judge(Board board)
    {
        if (!HasLegalMove(board))
            return JudgeNoMoves(board);

        if (Evaluation.IsInsufficientMaterial(board))
            return Draw(GameEndReason.InsufficientMaterial);

        if (board.CountRepetitions() >= RepetitionLimit)
            return Draw(GameEndReason.ThreefoldRepetition);

        return board.HalfmoveClock >= FiftyMoveHalfmoves ? Draw(GameEndReason.FiftyMoveRule) : null;
    }

    /// <summary>Running out of time is only a draw when the opponent has nothing but a king.</summary>
    public static Verdict JudgeTimeout(Board board, Seat flagged)
    {
        var winner = flagged.Opposite();
        var hasLoneKing = BitOperations.PopCount(board.ColorOccupancy((int)winner)) == 1;

        return hasLoneKing ? Draw(GameEndReason.Timeout) : Win(winner, GameEndReason.Timeout);
    }

    public static Verdict Win(Seat winner, GameEndReason reason)
        => new(winner == Seat.White ? GameOutcome.WhiteWins : GameOutcome.BlackWins, reason);

    public static Verdict Draw(GameEndReason reason) => new(GameOutcome.Draw, reason);

    private static Verdict JudgeNoMoves(Board board)
        => MoveGenerator.IsInCheck(board)
            ? Win(board.Turn().Opposite(), GameEndReason.Checkmate)
            : Draw(GameEndReason.Stalemate);

    private static bool HasLegalMove(Board board)
    {
        var list = new MoveList();
        MoveGenerator.Generate(board, ref list);
        return list.Count > 0;
    }
}
