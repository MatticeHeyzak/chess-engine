using ChessEngine.Core.Main;
using Raylib_cs;

namespace ChessEngine.Ui;

/// <summary>
/// Where each control of the position editor panel sits. Drawing and mouse handing both read it,
/// so they cannot disagree where a button or palette slot is.
/// </summary>
public sealed class EditorPanelLayout(BoardLayout board)
{
    /// <summary>Every piece offered in the palette: white row first, then black.</summary>
    public static readonly int[] PaletteItems =
    [
        .. from color in new[] { Piece.White, Piece.Black }
           from type in Enumerable.Range(Piece.Pawn, Piece.King)
           select Piece.MakePiece(color, type)
    ];

    private const float Padding = 16, Gap = 10, TitleHeight = 36, RowHeight = 44, MessageHeight = 40;
    private const int PaletteRows = 2;

    private Rectangle Inner => new(
        board.SidebarRect.X + Padding,
        board.SidebarRect.Y + Padding,
        board.SidebarRect.Width - Padding * 2,
        board.SidebarRect.Height - Padding * 2);

    private float SlotSize => Inner.Width / Piece.King; // one column per piece type
    private float PaletteTop => Inner.Y + TitleHeight + Gap;
    private float PaletteBottom => PaletteTop + SlotSize * PaletteRows;

    // Top-down
    public Rectangle Title => Row(Inner.Y, TitleHeight);
    public Rectangle SideToMoveButton(int color) => Half(Row(PaletteBottom + Gap, RowHeight), color);
    public Rectangle InvalidPositionsRow => Row(PaletteBottom + Gap * 2 + RowHeight, RowHeight);
    public Rectangle ClearButton => Half(ClearResetRow, 0);
    public Rectangle ResetButton => Half(ClearResetRow, 1);

    // Bottom-up
    public Rectangle BackButton => Row(Inner.Y + Inner.Height - RowHeight, RowHeight);
    public Rectangle PlayButton(int color) => Half(PlayRow, color);
    public Rectangle Message => Row(PlayRow.Y - Gap - MessageHeight, MessageHeight);

    private Rectangle ClearResetRow => Row(InvalidPositionsRow.Y + RowHeight + Gap, RowHeight);
    private Rectangle PlayRow => Row(BackButton.Y - Gap - RowHeight, RowHeight);

    public Rectangle PaletteSlot(int piece)
    {
        var column = Piece.TypeOf(piece) - Piece.Pawn;
        var row = Piece.ColorOf(piece);
        return new Rectangle(Inner.X + column * SlotSize, PaletteTop + row * SlotSize, SlotSize, SlotSize);
    }

    private Rectangle Row(float y, float height) => new(Inner.X, y, Inner.Width, height);

    private static Rectangle Half(Rectangle row, int index)
    {
        var width = (row.Width - Gap) / 2;
        return new Rectangle(row.X + index * (width + Gap), row.Y, width, row.Height);
    }
}
