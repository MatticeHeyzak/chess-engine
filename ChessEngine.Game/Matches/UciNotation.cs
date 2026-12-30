using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;
using ChessEngine.Core.MoveGen;

namespace ChessEngine.Game.Matches;

/// <summary>Resolves UCI text against the legal moves, which doubles as legality validation.</summary>
public static class UciNotation
{
    public static bool TryFindLegalMove(Board board, string uci, out Move move)
    {
        var list = new MoveList();
        MoveGenerator.Generate(board, ref list);

        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].ToString() != uci)
                continue;

            move = list[i];
            return true;
        }

        move = Move.Null;
        return false;
    }
}
