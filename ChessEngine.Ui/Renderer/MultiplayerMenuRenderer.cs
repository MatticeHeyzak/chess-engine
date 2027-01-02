using ChessEngine.Ui.Online;

namespace ChessEngine.Ui.Renderer;

/// <summary>Chooses between hosting and joining.</summary>
public sealed class MultiplayerMenuRenderer(GameSession session, OnlineFlow online) : IRenderer
{
    public void Draw()
    {
        if (session.Screen != Screen.MultiplayerMenu)
            return;

        var panel = Gui.ScreenPanel(460, 320, "Play a friend");

        if (Gui.Button(Gui.Row(panel, 80, 56), "Host a game", primary: true))
            online.OpenHost();
        if (Gui.Button(Gui.Row(panel, 152, 56), "Join a game"))
            online.OpenJoin();
        if (Gui.Button(Gui.Row(panel, 240, 48), "Back"))
            session.ToMenu();
    }

    public void Load() { }
    public void Unload() { }
}
