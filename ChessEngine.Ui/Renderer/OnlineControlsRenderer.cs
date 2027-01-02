using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Transport;
using ChessEngine.Server;
using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Widgets;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

/// <summary>Connection status, offers, disconnect banners and game actions.</summary>
public sealed class OnlineControlsRenderer(GameSession session, OnlineFlow online, BoardLayout layout) : IRenderer
{
    private const int FontSize = 16, ButtonFontSize = 18;
    private readonly ConfirmButton _takeback = new("Takeback");
    private readonly ConfirmButton _draw = new("Draw");
    private readonly ConfirmButton _resign = new("Resign");

    public void Draw()
    {
        if (session.Screen != Screen.Playing || online.Client is not { Game: { } game } client)
            return;

        var area = SidebarRenderer.Footer(layout.SidebarRect, SidebarRenderer.OnlineControlsHeight);
        Gui.TextFitted(DescribeConnection(client, game), area with { Height = 20 }, FontSize, Theme.TextDim);
        Gui.TextWrapped(
            DescribeSituation(client), area with { Y = area.Y + 30, Height = 56 }, FontSize, Theme.Text);
        DrawActions(area with { Y = area.Y + area.Height - 40, Height = 40 }, client, game);
    }

    public void Load() { }
    public void Unload() { }

    private static string DescribeConnection(OnlineClient client, OnlineGame game)
    {
        if (client.Connection != ConnectionState.Connected)
            return "Reconnecting...";

        var ping = client.PingMs is { } milliseconds ? $"{milliseconds} ms" : "measuring";
        var turn = game.IsMovePending ? "Sending move..." : game.Turn == game.MySeat ? "Your turn" : "Their turn";
        return $"Connected ({ping}) - {turn}";
    }

    private static string DescribeSituation(OnlineClient client) => client.OpponentState switch
    {
        PresenceState.Reconnecting
            => $"Opponent disconnected, waiting {ClockDisplay.Format(client.OpponentGraceLeft)}",
        PresenceState.GraceExpired => "Your opponent has not come back.",
        _ when client.Offers.Incoming is { } offer => $"Your opponent offers a {Name(offer.Kind)}.",
        _ when client.Offers.Outgoing is { } kind => $"Waiting for an answer to your {Name(kind)} offer...",
        _ => client.Notice ?? ""
    };

    private static string Name(OfferKind kind) => kind.ToString().ToLowerInvariant();

    private void DrawActions(Rectangle row, OnlineClient client, OnlineGame game)
    {
        if (client is { IsHost: true, OpponentState: PresenceState.GraceExpired })
            DrawAbsenceChoices(row);
        else if (client.Offers.Incoming is not null)
            DrawAnswer(row, client);
        else
            DrawGameActions(row, client, game);
    }

    private void DrawAbsenceChoices(Rectangle row)
    {
        if (Gui.Button(Gui.Cell(row, 0, 3), "Wait", fontSize: ButtonFontSize))
            online.ResolveAbsence(AbsenceDecision.Wait);
        if (Gui.Button(Gui.Cell(row, 1, 3), "Abort", fontSize: ButtonFontSize))
            online.ResolveAbsence(AbsenceDecision.Abort);
        if (Gui.Button(Gui.Cell(row, 2, 3), "Claim win", primary: true, fontSize: ButtonFontSize))
            online.ResolveAbsence(AbsenceDecision.ClaimWin);
    }

    private static void DrawAnswer(Rectangle row, OnlineClient client)
    {
        if (Gui.Button(Gui.Cell(row, 0, 2), "Accept", primary: true, fontSize: ButtonFontSize))
            client.Answer(accept: true);
        if (Gui.Button(Gui.Cell(row, 1, 2), "Decline", fontSize: ButtonFontSize))
            client.Answer(accept: false);
    }

    private void DrawGameActions(Rectangle row, OnlineClient client, OnlineGame game)
    {
        var canOffer = client.Connection == ConnectionState.Connected && !game.IsPaused
                       && client.Offers.Outgoing is null;
        var ownMoveAt = game.Turn == game.MySeat ? 2 : 1;

        if (_takeback.Draw(Gui.Cell(row, 0, 3), canOffer && game.PlayedMoves.Count >= ownMoveAt))
            client.Propose(OfferKind.Takeback);
        if (_draw.Draw(Gui.Cell(row, 1, 3), canOffer))
            client.Propose(OfferKind.Draw);
        if (_resign.Draw(Gui.Cell(row, 2, 3), client.Connection == ConnectionState.Connected))
            client.SendResign();
    }
}
