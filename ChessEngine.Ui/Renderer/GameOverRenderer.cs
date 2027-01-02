using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Transport;
using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Play;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

public class GameOverRenderer(
    GameSession session, Table table, GameFlow flow, BotGames bots, OnlineFlow online, GameArchive archive)
    : IRenderer
{
    public void Draw()
    {
        if (session.Screen != Screen.GameOver || table.Game is not { Result: { } result } game)
            return;

        Raylib.DrawRectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight(), Theme.Overlay);
        var panel = Gui.Panel(460, 440, ResultText.Title(result));
        Gui.TextCentered(ResultText.Reason(result), Gui.Row(panel, 64, 28), 22, Theme.TextDim);

        if (game.IsOnline)
            DrawRematch(Gui.Row(panel, 108, 52));
        else if (Gui.Button(Gui.Row(panel, 108, 52), "Restart", primary: true))
            bots.Restart();

        if (Gui.Button(Gui.Row(panel, 172, 52), "Review game"))
            flow.OpenReplay();
        if (Gui.Button(Gui.Row(panel, 236, 52), "Save game"))
            flow.SaveCurrent();
        if (Gui.Button(Gui.Row(panel, 300, 52), "Back to menu"))
            flow.LeaveToMenu();

        Gui.TextFitted(archive.Status, Gui.Row(panel, 364, 24), 18, Theme.TextDim);
        Gui.TextFitted(online.Client?.Error ?? "", Gui.Row(panel, 396, 24), 18, Theme.Check);
    }

    public void Load() { }
    public void Unload() { }

    private void DrawRematch(Rectangle area)
    {
        var client = online.Client;
        var isAvailable = client is { Connection: ConnectionState.Connected, OpponentState: PresenceState.Connected };

        if (!isAvailable)
            Gui.Button(area, "Rematch unavailable", enabled: false);
        else if (client!.Offers.Incoming?.Kind == OfferKind.Rematch)
        {
            if (Gui.Button(area, "Accept rematch", primary: true))
                client.Answer(accept: true);
        }
        else if (client.Offers.Outgoing == OfferKind.Rematch)
            Gui.Button(area, "Waiting for opponent...", enabled: false);
        else if (Gui.Button(area, "Rematch (swap colours)", primary: true))
            client.Propose(OfferKind.Rematch);
    }
}
