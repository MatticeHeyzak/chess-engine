using ChessEngine.Core.Main;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Matches;

/// <summary>Summarizes captured material for the sidebar.</summary>
public static class MaterialTally
{
    private static readonly int[] PieceValues = [0, 1, 3, 3, 5, 9, 0];

    public static IEnumerable<int> CapturedBy(IEnumerable<PlayedMove> moves, Seat seat)
        => moves.Select(played => played.Captured)
            .Where(piece => piece != Piece.None && Piece.ColorOf(piece) != (int)seat)
            .OrderByDescending(Piece.TypeOf);

    public static int Advantage(IReadOnlyCollection<PlayedMove> moves, Seat seat)
        => ValueOf(CapturedBy(moves, seat)) - ValueOf(CapturedBy(moves, seat.Opposite()));

    private static int ValueOf(IEnumerable<int> pieces)
        => pieces.Sum(piece => PieceValues[Piece.TypeOf(piece)]);
}
