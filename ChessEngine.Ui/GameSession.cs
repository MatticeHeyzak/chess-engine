using ChessEngine.Game.Records;

namespace ChessEngine.Ui;

public enum Screen
{
    Menu,
    Playing,
    GameOver,
    Replay,
    Settings,
    Editor,
    MultiplayerMenu,
    HostLobby,
    JoinLobby,
    Reconnecting
}

public enum SideChoice
{
    White,
    Black,
    Random
}

/// <summary>Turns a colour preference into an actual seat.</summary>
public static class SideChoiceExtensions
{
    public static Seat ToSeat(this SideChoice choice) => choice switch
    {
        SideChoice.White => Seat.White,
        SideChoice.Black => Seat.Black,
        _ => System.Random.Shared.Next(2) == 0 ? Seat.White : Seat.Black
    };
}

/// <summary>Which screen is showing. Game state lives elsewhere.</summary>
public sealed class GameSession
{
    public Screen Screen { get; private set; } = Screen.Menu;

    /// <summary>True when the editor was opened to choose a position for hosting.</summary>
    public bool IsEditingForHost { get; private set; }

    public bool ShowsGameBoard
        => Screen is Screen.Playing or Screen.GameOver or Screen.Replay or Screen.Reconnecting;

    public void Show(Screen screen) => Screen = screen;

    public void ToMenu() => Show(Screen.Menu);

    public void OpenSettings() => Show(Screen.Settings);

    public void OpenEditor(bool forHost = false)
    {
        IsEditingForHost = forHost;
        Show(Screen.Editor);
    }
}
