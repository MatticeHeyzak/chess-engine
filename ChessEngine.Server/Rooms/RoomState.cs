using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Server.Rooms;

/// <summary>Everything the room's collaborators share; touched only by the room loop.</summary>
internal sealed class RoomState(RoomSettings settings, TimeProvider time)
{
    public RoomSettings Settings => settings;
    public TimeProvider Time => time;
    public Roster Roster { get; } = new();
    public LobbyStateMachine Lobby { get; } = new();
    public OfferDesk Offers { get; } = new();
    public ActiveGame? Game { get; private set; }

    public void RosterChanged()
    {
        if (Lobby.Phase == LobbyPhase.InGame)
            return;

        var everyGuestIsReady = Roster.Slots.All(slot => slot.IsHost || slot.IsReady);
        Lobby.RosterChanged(Roster.Slots.Count, everyGuestIsReady);
        Roster.Broadcast(DescribeLobby());

        if (!settings.HasLocalHost)
            TryStartGame();
    }

    public bool TryStartGame()
    {
        if (Lobby.Phase != LobbyPhase.ReadyToStart)
            return false;

        Lobby.StartGame();
        BeginGame();
        return true;
    }

    public void StartRematch()
    {
        foreach (var slot in Roster.Slots)
            slot.Seat = slot.Seat.Opposite();

        BeginGame();
    }

    public LobbyUpdate DescribeLobby()
    {
        LobbyPlayer[] players =
        [
            .. Roster.Slots.Select(slot => new LobbyPlayer(slot.Name, slot.Seat, slot.IsReady, slot.IsHost))
        ];

        return new LobbyUpdate(players, settings.TimeControl, settings.StartFen);
    }

    private void BeginGame()
    {
        Offers.Clear();
        Game = new ActiveGame(Roster, Offers, settings, time);
        Game.Begin();
    }
}
