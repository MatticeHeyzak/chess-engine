using ChessEngine.Ui.Online;
using ChessEngine.Ui.Updates;

namespace ChessEngine.Ui.Play;

/// <summary>Moves between playing, results and replay.</summary>
public sealed class GameFlow(GameSession session, Table table, OnlineFlow online, GameArchive archive) : IUpdatable
{
    public void Update()
    {
        var isInPlay = session.Screen is Screen.Playing or Screen.Reconnecting;
        if (!isInPlay || table.Game is not { Result: not null })
            return;

        session.Show(Screen.GameOver);
        SaveCurrent();
    }

    public void SaveCurrent()
    {
        if (table.Game is { } game)
            archive.Save(game.ToRecord());
    }

    public void OpenReplay()
    {
        table.OpenReplay();
        session.Show(Screen.Replay);
    }

    public void CloseReplay()
    {
        table.CloseReplay();
        session.Show(Screen.GameOver);
    }

    public void LeaveToMenu()
    {
        online.Leave();
        table.Clear();
        session.ToMenu();
    }
}
