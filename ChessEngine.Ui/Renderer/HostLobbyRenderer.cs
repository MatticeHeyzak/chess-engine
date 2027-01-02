using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Widgets;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

/// <summary>Shows the invite and waits for the opponent.</summary>
public sealed class HostLobbyRenderer(GameSession session, OnlineFlow online) : IRenderer
{
    private const int FontSize = 18, InviteSize = 28;
    private readonly CopyButton _copyInvite = new("Copy invite");
    private readonly CopyButton _copyAddress = new("Copy");

    public void Draw()
    {
        if (session.Screen != Screen.HostLobby || (!online.IsCreating && online.Hosting is null))
            return;

        var panel = Gui.ScreenPanel(600, 520, "Your game");

        if (online.Hosting is { } hosting)
            DrawLobby(panel, hosting);
        else
            Gui.TextCentered($"Preparing connection{Dots()}", Gui.Row(panel, 200, 30), 22, Theme.Text);

        if (Gui.Button(Gui.Row(panel, 460, 44), "Cancel"))
            online.Leave();
    }

    public void Load() { }
    public void Unload() { }

    private void DrawLobby(Rectangle panel, HostingSession hosting)
    {
        var status = hosting.Status;
        DrawInvite(panel, hosting, status);
        DrawAddress(Gui.Row(panel, 204, 36), status.LanAddresses);
        DrawOpponent(panel);
    }

    private void DrawInvite(Rectangle panel, HostingSession hosting, HostingStatus status)
    {
        var message = Gui.Row(panel, 92, 40);
        var action = Gui.Row(panel, 144, 44);

        switch (status.Stage)
        {
            case HostingStage.InviteReady:
                Gui.TextCentered("Send this invite to your friend", Gui.Row(panel, 62, 24), FontSize, Theme.TextDim);
                Gui.TextFitted(status.Invite!, message, InviteSize, Theme.Text);
                _copyInvite.Draw(action, status.Invite!);
                break;
            case HostingStage.InternetUnavailable:
                Gui.TextWrapped(status.Error!, message, FontSize, Theme.Check);
                if (Gui.Button(action, "Retry internet invite"))
                    hosting.OpenTunnel();
                break;
            default:
                Gui.TextCentered(Describe(status), message, 22, Theme.Text);
                break;
        }
    }

    private static string Describe(HostingStatus status) => status.Stage switch
    {
        HostingStage.Downloading => $"Downloading helper {status.DownloadPercent}%{Dots()}",
        HostingStage.Connecting => $"Creating your invite{Dots()}",
        _ => $"Preparing connection{Dots()}"
    };

    private void DrawAddress(Rectangle row, IReadOnlyList<string> addresses)
    {
        if (addresses.Count == 0)
        {
            Gui.TextCentered("No local network found", row, FontSize, Theme.TextDim);
            return;
        }

        Gui.TextFitted($"Same network: {addresses[0]}", row with { Width = row.Width - 110 }, FontSize, Theme.TextDim);
        _copyAddress.Draw(row with { X = row.X + row.Width - 100, Width = 100 }, addresses[0]);
    }

    private void DrawOpponent(Rectangle panel)
    {
        var guest = online.Client?.Lobby?.Players.FirstOrDefault(player => !player.IsHost);
        var text = guest is null
            ? $"Waiting for opponent{Dots()}"
            : $"{guest.Name} - {(guest.IsReady ? "Ready" : "Not ready yet")}";

        Gui.TextFitted(text, Gui.Row(panel, 290, 32), 24, guest?.IsReady == true ? Theme.Accent : Theme.Text);

        if (Gui.Button(Gui.Row(panel, 390, 52), "Start", primary: true, enabled: guest?.IsReady == true))
            online.StartGame();
    }

    // Animated dots show that the screen is not frozen.
    private static string Dots() => new('.', 1 + (int)(Raylib.GetTime() * 2) % 3);
}
