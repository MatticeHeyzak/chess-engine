using System.Numerics;
using ChessEngine.Core.Main;
using Raylib_cs;

namespace ChessEngine.Ui.Updates;

/// <summary>
/// Drag and drop for the position editor. A piece is picked up from the palette (copying it)
/// or from the board (moving it). Dropping it on a square places it; dropping a board piece
/// off the board deletes it. A right click on a square deletes its piece.
/// </summary>
public sealed class PositionEditorInteraction(
    GameSession session, PositionEditor editor, BoardLayout layout, EditorPanelLayout panel) : IUpdatable
{
    public int HeldPiece { get; private set; } = Piece.None;

    /// <summary>The square the held piece came from, or <see cref="Square.None"/> if it came from the palette.</summary>
    public int HeldFrom { get; private set; } = Square.None;

    public bool IsHolding => HeldPiece != Piece.None;

    public void Update()
    {
        if (session.Screen != Screen.Editor)
        {
            Hold(Piece.None, Square.None);
            return;
        }

        var mouse = Raylib.GetMousePosition();

        if (Raylib.IsMouseButtonPressed(MouseButton.Left))
            PickUp(mouse);
        else if (Raylib.IsMouseButtonReleased(MouseButton.Left))
            Release(mouse);
        else if (Raylib.IsMouseButtonPressed(MouseButton.Right))
            RemoveAt(mouse);
    }

    private void PickUp(Vector2 mouse)
    {
        var square = SquareAt(mouse);

        if (square != Square.None)
            Hold(editor.PieceAt(square), from: square);
        else
            Hold(PaletteItemAt(mouse), from: Square.None);
    }

    private void Release(Vector2 mouse)
    {
        if (!IsHolding)
            return;

        var target = SquareAt(mouse);

        if (target != Square.None)
            DropOn(target);
        else if (HeldFrom != Square.None)
            editor.Remove(HeldFrom);

        Hold(Piece.None, Square.None);
    }

    private void DropOn(int target)
    {
        if (HeldFrom == Square.None)
            editor.Place(HeldPiece, target);
        else if (HeldFrom != target)
            editor.Move(HeldFrom, target);
    }

    private void RemoveAt(Vector2 mouse)
    {
        var square = SquareAt(mouse);
        if (square != Square.None)
            editor.Remove(square);
    }

    private void Hold(int piece, int from)
    {
        HeldPiece = piece;
        HeldFrom = piece == Piece.None ? Square.None : from;
    }

    private int SquareAt(Vector2 mouse) => layout.ScreenToSquare((int)mouse.X, (int)mouse.Y);

    private int PaletteItemAt(Vector2 mouse)
    {
        foreach (var piece in EditorPanelLayout.PaletteItems)
        {
            if (Raylib.CheckCollisionPointRec(mouse, panel.PaletteSlot(piece)))
                return piece;
        }

        return Piece.None;
    }
}
