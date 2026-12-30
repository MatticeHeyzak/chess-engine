using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;

namespace ChessEngine.Game.Records;

/// <summary>A side of the board, typed so it cannot be confused with other integers.</summary>
public enum Seat
{
    White = Piece.White,
    Black = Piece.Black
}

/// <summary>Small conversions between seats and boards.</summary>
public static class SeatExtensions
{
    public static Seat Opposite(this Seat seat) => seat == Seat.White ? Seat.Black : Seat.White;

    public static Seat Turn(this Board board) => (Seat)board.SideToMove;
}
