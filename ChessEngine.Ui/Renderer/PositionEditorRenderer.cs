using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;
using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Play;
using ChessEngine.Ui.Updates;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

public sealed class PositionEditorRenderer(
    GameSession session,
    PositionEditor editor,
    BoardLayout layout,
    EditorPanelLayout panel,
    PositionEditorInteraction interaction,
    BotGames bots,
    HostSetup hostSetup) : IRenderer
{
    private const float DragScale = 1.1f;
    private const int ButtonFontSize = 18, MessageFontSize = 16;

    private static readonly int[] Colors = [Piece.White, Piece.Black];
    private static readonly string[] ColorNames = ["White", "Black"]; // indexed by color

    private readonly PieceTextures _textures = new();

    public void Load() => _textures.Load(Path.Combine(AppContext.BaseDirectory, "Assets"));
    public void Unload() => _textures.Unload();

    public void Draw()
    {
        if (session.Screen != Screen.Editor)
            return;

        DrawBoardPieces();
        DrawPanel();
        DrawHeldPiece();
    }

    private void DrawBoardPieces()
    {
        for (var square = 0; square < Square.Count; square++)
        {
            var piece = editor.PieceAt(square);
            if (piece == Piece.None || square == interaction.HeldFrom)
                continue;

            _textures.Draw(piece, layout.GetSquareRect(square));
        }
    }

    private void DrawPanel()
    {
        Raylib.DrawRectangleRounded(layout.SidebarRect, 0.03f, 10, Theme.Panel);
        Gui.TextCentered("Set up position", panel.Title, 28, Theme.Text);

        DrawPalette();
        DrawSideToMove();
        DrawInvalidPositionsToggle();
        DrawClearAndReset();
        DrawMessage();

        if (session.IsEditingForHost)
            DrawUsePosition();
        else
            DrawPlayButtons();

        if (Gui.Button(panel.BackButton, "Back", fontSize: 20) || Raylib.IsKeyPressed(KeyboardKey.Escape))
            Leave();
    }

    private void Leave() => session.Show(session.IsEditingForHost ? Screen.HostLobby : Screen.Menu);

    private void DrawPalette()
    {
        foreach (var piece in EditorPanelLayout.PaletteItems)
            _textures.Draw(piece, panel.PaletteSlot(piece));
    }

    private void DrawSideToMove()
    {
        foreach (var color in Colors)
        {
            var isSelected = editor.SideToMove == color;
            if (Gui.Button(panel.SideToMoveButton(color), $"{ColorNames[color]} moves", isSelected, ButtonFontSize))
                editor.SetSideToMove(color);
        }
    }

    private void DrawInvalidPositionsToggle()
    {
        const int labelSize = 16;
        const float toggleWidth = 48, toggleHeight = 26;

        var row = panel.InvalidPositionsRow;
        Raylib.DrawText("Allow invalid positions", (int)row.X, (int)(row.Y + (row.Height - labelSize) / 2), labelSize, Theme.Text);

        var toggle = new Rectangle(
            row.X + row.Width - toggleWidth, row.Y + (row.Height - toggleHeight) / 2, toggleWidth, toggleHeight);
        if (Gui.Toggle(toggle, editor.AllowInvalidPositions))
            editor.ToggleAllowInvalidPositions();
    }

    private void DrawClearAndReset()
    {
        if (Gui.Button(panel.ClearButton, "Clear", fontSize: ButtonFontSize))
            editor.Clear();

        if (Gui.Button(panel.ResetButton, "Reset", fontSize: ButtonFontSize))
            editor.Reset();
    }

    private void DrawMessage()
    {
        if (!editor.IsPlayable)
            Gui.TextWrapped(PositionValidator.Describe(editor.Issue), panel.Message, MessageFontSize, Theme.Check);
    }

    private void DrawPlayButtons()
    {
        foreach (var color in Colors)
        {
            // SideChoice.White and SideChoice.Black have the same values as the piece colours.
            if (Gui.Button(panel.PlayButton(color), $"Play {ColorNames[color]}", primary: true,
                    fontSize: ButtonFontSize, enabled: editor.IsPlayable))
                bots.StartFrom(editor.ToFen(), (SideChoice)color);
        }
    }

    private void DrawUsePosition()
    {
        var left = panel.PlayButton(Piece.White);
        var right = panel.PlayButton(Piece.Black);
        var area = left with { Width = right.X + right.Width - left.X };

        if (!Gui.Button(area, "Use this position", primary: true, fontSize: ButtonFontSize, enabled: editor.IsPlayable))
            return;

        hostSetup.CustomFen = editor.ToFen();
        session.Show(Screen.HostLobby);
    }

    private void DrawHeldPiece()
    {
        if (!interaction.IsHolding)
            return;

        var mouse = Raylib.GetMousePosition();
        var size = layout.SquareSize * DragScale;

        var target = layout.ScreenToSquare((int)mouse.X, (int)mouse.Y);
        if (target != Square.None)
            Raylib.DrawRectangleLinesEx(layout.GetSquareRect(target), 3, new Color(255, 255, 255, 160));

        _textures.Draw(interaction.HeldPiece,
            new Rectangle(mouse.X - size / 2, mouse.Y - size / 2, size, size));
    }
}
