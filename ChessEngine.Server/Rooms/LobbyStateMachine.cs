namespace ChessEngine.Server.Rooms;

/// <summary>Stages of a session before and after the first game starts.</summary>
public enum LobbyPhase
{
    WaitingForOpponent,
    Gathering,
    ReadyToStart,
    InGame
}

/// <summary>Guarantees a game can only start when two willing players are present.</summary>
public sealed class LobbyStateMachine
{
    private const int PlayersPerGame = 2;

    public LobbyPhase Phase { get; private set; } = LobbyPhase.WaitingForOpponent;

    public void RosterChanged(int playerCount, bool everyGuestIsReady)
    {
        if (Phase == LobbyPhase.InGame)
            throw new InvalidOperationException("The lobby is closed once the game has started.");

        Phase = playerCount < PlayersPerGame ? LobbyPhase.WaitingForOpponent
            : everyGuestIsReady ? LobbyPhase.ReadyToStart
            : LobbyPhase.Gathering;
    }

    public void StartGame()
    {
        if (Phase != LobbyPhase.ReadyToStart)
            throw new InvalidOperationException($"A game cannot start while the lobby is {Phase}");

        Phase = LobbyPhase.InGame;
    }
}
