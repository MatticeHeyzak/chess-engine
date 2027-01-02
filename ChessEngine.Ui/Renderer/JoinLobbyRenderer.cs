using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Widgets;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

/// <summary>The join form, then the guest's side of the lobby.</summary>
public sealed class JoinLobbyRenderer(
    GameSession session, OnlineFlow online, TextField nameField, TextField inviteField) : IRenderer
{
    private const int FontSize = 18, MaxListedHosts = 3;

    public void Draw()
    {
        if (session.Screen != Screen.JoinLobby)
            return;

        var panel = Gui.ScreenPanel(560, 552, "Join a game");

        if (online.Client is { } client)
            DrawLobby(panel, client);
        else
            DrawForm(panel);
    }

    public void Load() { }
    public void Unload() { }

    private void DrawForm(Rectangle panel)
    {
        nameField.Draw(Gui.Row(panel, 70, 40));
        DrawInviteRow(Gui.Row(panel, 122, 40));

        if (Gui.Button(Gui.Row(panel, 176, 48), "Join", primary: true))
            online.Join(inviteField.Text, nameField.Text);

        Gui.TextWrapped(online.Error ?? "", Gui.Row(panel, 236, 44), FontSize, Theme.Check);
        DrawLanHosts(panel);

        if (Gui.Button(Gui.Row(panel, 492, 44), "Back"))
            online.OpenMenu();
    }

    private void DrawInviteRow(Rectangle row)
    {
        inviteField.Draw(row with { Width = row.Width - 108 });

        if (Gui.Button(row with { X = row.X + row.Width - 100, Width = 100 }, "Paste", fontSize: FontSize))
            inviteField.Text = (Raylib.GetClipboardText_() ?? "").Trim();
    }

    private void DrawLanHosts(Rectangle panel)
    {
        var hosts = online.LanHosts;
        var title = hosts.Count == 0 ? "Looking for games on your network..." : "Games on your network";
        Gui.TextCentered(title, Gui.Row(panel, 292, 24), FontSize, Theme.TextDim);

        for (var i = 0; i < Math.Min(hosts.Count, MaxListedHosts); i++)
        {
            var area = Gui.Row(panel, 322 + i * 48, 42);
            if (Gui.Button(area, $"{hosts[i].Name}  ({hosts[i].Address})", fontSize: FontSize))
                online.Join(hosts[i].Address, nameField.Text);
        }
    }

    private void DrawLobby(Rectangle panel, OnlineClient client)
    {
        if (client.Lobby is { } lobby)
            DrawReady(panel, client, lobby);
        else
            Gui.TextCentered("Connecting...", Gui.Row(panel, 220, 30), 24, Theme.Text);

        if (Gui.Button(Gui.Row(panel, 492, 44), "Leave"))
            online.Leave();
    }

    private void DrawReady(Rectangle panel, OnlineClient client, LobbyUpdate lobby)
    {
        for (var i = 0; i < lobby.Players.Count; i++)
        {
            var player = lobby.Players[i];
            var text = $"{player.Name} plays {player.Seat}";
            Gui.TextFitted(text, Gui.Row(panel, 90 + i * 40, 32), 24, Theme.Text);
        }

        Gui.TextCentered($"Time: {lobby.TimeControl?.Label ?? "Untimed"}", Gui.Row(panel, 190, 28), 20, Theme.TextDim);

        var isReady = FindMe(lobby)?.IsReady == true;
        if (Gui.Button(Gui.Row(panel, 260, 56), isReady ? "Ready - waiting for start" : "I'm ready", !isReady))
            client.SetReady(!isReady);
    }

    // With a headless server both players are guests, so the name tells them apart.
    private LobbyPlayer? FindMe(LobbyUpdate lobby)
    {
        var guests = lobby.Players.Where(player => !player.IsHost).ToList();
        return guests.Count == 1 ? guests[0] : guests.FirstOrDefault(player => player.Name == nameField.Text);
    }
}
