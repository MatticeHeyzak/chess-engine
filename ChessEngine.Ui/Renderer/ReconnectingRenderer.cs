using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Play;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

/// <summary>Explains a lost connection while the client retries.</summary>
public sealed class ReconnectingRenderer(GameSession session, OnlineFlow online, GameFlow flow) : IRenderer
{
    public void Draw()
    {
        if (session.Screen != Screen.Reconnecting)
            return;

        Raylib.DrawRectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight(), Theme.Overlay);
        var panel = Gui.Panel(460, 240, "Connection lost");
        var dots = new string('.', 1 + (int)(Raylib.GetTime() * 2) % 3);
        var attempt = online.Client?.Attempt ?? 0;

        Gui.TextCentered($"Reconnecting (attempt {attempt}){dots}", Gui.Row(panel, 90, 28), 22, Theme.Text);

        if (!Gui.Button(Gui.Row(panel, 160, 52), "Save and leave"))
            return;

        flow.SaveCurrent();
        flow.LeaveToMenu();
    }

    public void Load() { }
    public void Unload() { }
}
