using ChessEngine.Core.Main;
using ChessEngine.Core.MoveGen;

namespace ChessEngine.Core.BoardState;

public enum PositionIssue
{
    None,

    // Always rejected: the engine cannot handle these.
    WrongKingCount,
    SideNotToMoveInCheck,

    // Rejected only when unusual positions are not allowed: they break chess rules but not the engine
    TooManyPawns,
    TooManyPieces,
    PawnOnBackRank
}

/// <summary>Decides whether a hand-built position can be played.</summary>
public static class PositionValidator
{
    private const int MaxPawnsPerSide = 8;
    private const int MaxPiecesPerSide = 16;

    /// <param name="pieces">64 piece codes, index = square.</param>
    public static PositionIssue Validate(ReadOnlySpan<int> pieces, int sideToMove, bool allowUnusualPositions)
    {
        var issue = CheckEngineRequirements(pieces, sideToMove);

        return issue != PositionIssue.None || allowUnusualPositions
            ? issue
            : CheckChessRules(pieces);
    }

    public static string Describe(PositionIssue issue) => issue switch
    {
        PositionIssue.None => "",
        PositionIssue.WrongKingCount => "Each side needs exactly one king.",
        PositionIssue.SideNotToMoveInCheck => "The side not to move can't be in check.",
        PositionIssue.TooManyPawns => $"A side can have at most {MaxPawnsPerSide} pawns.",
        PositionIssue.TooManyPieces => $"A side can have at most {MaxPiecesPerSide} pieces.",
        PositionIssue.PawnOnBackRank => "Pawns can't be on the first or last rank.",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, null)
    };

    private static PositionIssue CheckEngineRequirements(ReadOnlySpan<int> pieces, int sideToMove)
    {
        if (pieces.Count(Piece.WhiteKing) != 1 || pieces.Count(Piece.BlackKing) != 1)
            return PositionIssue.WrongKingCount;

        var board = Fen.Parse(Fen.FromPieces(pieces, sideToMove));
        var waitingSide = sideToMove ^ 1;

        return MoveGenerator.IsSquareAttacked(board, board.KingSquare(waitingSide), sideToMove)
            ? PositionIssue.SideNotToMoveInCheck
            : PositionIssue.None;
    }

    private static PositionIssue CheckChessRules(ReadOnlySpan<int> pieces)
    {
        for (var color = Piece.White; color <= Piece.Black; color++)
        {
            if (pieces.Count(Piece.MakePiece(color, Piece.Pawn)) > MaxPawnsPerSide)
                return PositionIssue.TooManyPawns;

            if (CountPieces(pieces, color) > MaxPiecesPerSide)
                return PositionIssue.TooManyPieces;
        }

        return HasPawnOnBackRank(pieces) ? PositionIssue.PawnOnBackRank : PositionIssue.None;
    }

    private static int CountPieces(ReadOnlySpan<int> pieces, int color)
    {
        var count = 0;
        foreach (var piece in pieces)
        {
            if (piece != Piece.None && Piece.ColorOf(piece) == color)
                count++;
        }

        return count;
    }

    private static bool HasPawnOnBackRank(ReadOnlySpan<int> pieces)
    {
        for (var file = 0; file < Square.BoardSize; file++)
        {
            if (Piece.TypeOf(pieces[Square.Make(file, 0)]) == Piece.Pawn
                || Piece.TypeOf(pieces[Square.Make(file, Square.MaxIndex)]) == Piece.Pawn)
                return true;
        }

        return false;
    }
}
