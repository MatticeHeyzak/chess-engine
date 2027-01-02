using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;
using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Play;
using ChessEngine.Ui.Widgets;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

public class SidebarRenderer(GameSession session, Table table, GameFlow flow, BoardLayout layout) : IRenderer
{
    public const float OnlineControlsHeight = 140;

    private const int IconSize = 30, IconStep = 18, CapturedHeight = 40, RowHeight = 27;
    private const float Padding = 16, Gap = 12, ReplayHeight = 100, ClockWidth = 96;
    private readonly PieceTextures _textures = new();

    public void Load() => _textures.Load(Path.Combine(AppContext.BaseDirectory, "Assets"));
    public void Unload() => _textures.Unload();

    /// <summary>The space above the bottom player's row, for mode-specific controls.</summary>
    public static Rectangle Footer(Rectangle sidebar, float height)
        => new(sidebar.X + Padding, sidebar.Y + sidebar.Height - Padding - CapturedHeight - Gap - height,
            sidebar.Width - Padding * 2, height);

    public void Draw()
    {
        if (!session.ShowsGameBoard || table.Game is not { } game)
            return;

        var r = layout.SidebarRect;
        Raylib.DrawRectangleRounded(r, 0.03f, 10, Theme.Panel);

        var inner = new Rectangle(r.X + Padding, r.Y + Padding, r.Width - Padding * 2, r.Height - Padding * 2);
        var topRow = inner with { Height = CapturedHeight };
        var bottomRow = topRow with { Y = inner.Y + inner.Height - CapturedHeight };
        var bottomSeat = layout.Flipped ? Seat.Black : Seat.White;
        DrawPlayerRow(game, bottomSeat.Opposite(), topRow);
        DrawPlayerRow(game, bottomSeat, bottomRow);

        var listTop = topRow.Y + CapturedHeight + Gap;
        var listBottom = bottomRow.Y - Gap - FooterHeight(game);
        DrawMoveList(new Rectangle(inner.X, listTop, inner.Width, listBottom - listTop));

        if (session.Screen == Screen.Replay)
            DrawReplayControls(Footer(r, ReplayHeight));
    }

    private float FooterHeight(ILiveGame game)
    {
        if (session.Screen == Screen.Replay)
            return ReplayHeight + Gap;

        return game.IsOnline ? OnlineControlsHeight + Gap : 0;
    }

    private void DrawPlayerRow(ILiveGame game, Seat seat, Rectangle row)
    {
        var x = row.X;
        foreach (var piece in MaterialTally.CapturedBy(table.VisibleMoves, seat))
        {
            _textures.Draw(piece, new Rectangle(x, row.Y + (row.Height - IconSize) / 2, IconSize, IconSize));
            x += IconStep;
        }

        var advantage = MaterialTally.Advantage(table.VisibleMoves, seat);
        if (advantage > 0)
            Raylib.DrawText($"+{advantage}", (int)x + IconSize - IconStep + 6, (int)row.Y + 10, 20, Theme.TextDim);

        if (session.Screen != Screen.Replay && game.Remaining(seat) is { } remaining)
            ClockDisplay.Draw(row with { X = row.X + row.Width - ClockWidth, Width = ClockWidth }, remaining);
    }

    private void DrawMoveList(Rectangle area)
    {
        var moves = table.Moves;
        var rows = Math.Max(1, (int)(area.Height / RowHeight));
        var totalRows = (moves.Count + 1) / 2;
        var focusRow = Math.Max(0, (Math.Max(table.VisiblePlies, 1) - 1) / 2);
        var first = Math.Max(0, focusRow - rows + 1); // keeps the current move in view
        var replay = session.Screen == Screen.Replay;
        var cellWidth = (area.Width - 40) / 2;

        for (var i = 0; i < rows && first + i < totalRows; i++)
        {
            var row = first + i;
            var y = area.Y + i * RowHeight;
            Raylib.DrawText($"{row + 1}.", (int)area.X, (int)y + 4, 20, Theme.TextDim);

            for (var k = 0; k < 2; k++)
            {
                var ply = row * 2 + k;
                if (ply >= moves.Count) break;

                var cell = new Rectangle(area.X + 40 + k * cellWidth, y, cellWidth - 4, RowHeight - 2);
                if (replay && ply + 1 == table.VisiblePlies)
                    Raylib.DrawRectangleRounded(cell, 0.3f, 6, Theme.Accent);
                if (replay && Gui.Clicked(cell))
                    table.Seek(ply + 1);

                Raylib.DrawText(moves[ply].Move.ToString(), (int)cell.X + 8, (int)y + 4, 20, Theme.Text);
            }
        }
    }

    private void DrawReplayControls(Rectangle area)
    {
        string[] labels = ["|<", "<", ">", ">|"];
        int[] targets = [0, table.VisiblePlies - 1, table.VisiblePlies + 1, table.Moves.Count];
        var buttons = area with { Height = 48 };

        for (var i = 0; i < labels.Length; i++)
            if (Gui.Button(Gui.Cell(buttons, i, labels.Length), labels[i]))
                table.Seek(targets[i]);

        if (Gui.Button(area with { Y = area.Y + 56, Height = 44 }, "Back to results", fontSize: 20))
            flow.CloseReplay();

        HandleReplayKeys();
    }

    private void HandleReplayKeys()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Left))
            table.Seek(table.VisiblePlies - 1);
        if (Raylib.IsKeyPressed(KeyboardKey.Right))
            table.Seek(table.VisiblePlies + 1);
        if (Raylib.IsKeyPressed(KeyboardKey.Home))
            table.Seek(0);
        if (Raylib.IsKeyPressed(KeyboardKey.End))
            table.Seek(table.Moves.Count);
    }
}
