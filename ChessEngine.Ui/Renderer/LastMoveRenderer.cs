using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Play;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

public class LastMoveRenderer(BoardLayout layout, GameSession session, Table table) : IRenderer
{
    public void Draw()
    {
        if (!session.ShowsGameBoard)
            return;

        var move = table.LastMove;
        if (move.IsNull)
            return;

        Raylib.DrawRectangleRec(layout.GetSquareRect(move.From), Theme.LastMove);
        Raylib.DrawRectangleRec(layout.GetSquareRect(move.To), Theme.LastMove);
    }

    public void Load() { }
    public void Unload() { }
}
