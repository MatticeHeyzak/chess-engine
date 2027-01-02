using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;
using ChessEngine.Game.Matches;
using ChessEngine.Ui.Updates;

namespace ChessEngine.Ui.Play;

/// <summary>Holds the current game and replay position for the board and sidebar.</summary>
public sealed class Table : IUpdatable
{
    public ILiveGame? Game { get; private set; }
    public ReplayViewer? Replay { get; private set; }

    /// <summary>Only valid while a game is shown.</summary>
    public Board DisplayBoard => Replay?.Board ?? Game!.Board;

    public IReadOnlyList<PlayedMove> Moves => Replay?.Moves ?? Game?.PlayedMoves ?? [];
    public int VisiblePlies => Replay?.Index ?? Moves.Count;
    public IReadOnlyList<PlayedMove> VisibleMoves => [..Moves.Take(VisiblePlies)];
    public Move LastMove => VisiblePlies > 0 ? Moves[VisiblePlies - 1].Move : Move.Null;

    public void Show(ILiveGame game)
    {
        Clear();
        Game = game;
    }

    public void Clear()
    {
        Game?.Dispose();
        Game = null;
        Replay = null;
    }

    public void OpenReplay() => Replay = Game is null ? null : new ReplayViewer(Game.ToRecord());

    public void CloseReplay() => Replay = null;

    public void Seek(int index) => Replay?.Seek(index);

    public void Update() => Game?.Update();
}
