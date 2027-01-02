using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Play;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

public class MenuRenderer(GameSession session, BotGames bots, OnlineFlow online) : IRenderer
{
    private static readonly string[] SideLabels = ["White", "Black", "Random"];

    public void Draw()
    {
        if (session.Screen != Screen.Menu)
            return;

        var panel = Gui.ScreenPanel(520, 420, "Chess");
        Gui.TextCentered("Play vs Bot", Gui.Row(panel, 76, 24), 22, Theme.TextDim);
        DrawSideButtons(Gui.Row(panel, 110, 56));

        if (Gui.Button(Gui.Row(panel, 196, 56), "Play a friend", primary: true))
            online.OpenMenu();
        if (Gui.Button(Gui.Row(panel, 264, 56), "Set up position"))
            session.OpenEditor();
        if (Gui.Button(Gui.Row(panel, 332, 56), "Settings"))
            session.OpenSettings();
    }

    public void Load() { }
    public void Unload() { }

    private void DrawSideButtons(Rectangle row)
    {
        for (var i = 0; i < SideLabels.Length; i++)
        {
            if (Gui.Button(Gui.Cell(row, i, SideLabels.Length), SideLabels[i]))
                bots.Start((SideChoice)i);
        }
    }
}
