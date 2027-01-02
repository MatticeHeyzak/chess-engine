using ChessEngine.Core.BoardState;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Ui.Play;

/// <summary>Steps through a saved game record.</summary>
public sealed class ReplayViewer
{
    private readonly GameRecord _record;

    public ReplayViewer(GameRecord record)
    {
        _record = record;
        Moves = BoardTimeline.Replay(record, record.Moves.Count).Moves;
        Board = BoardTimeline.Replay(record, 0).Board;
    }

    public IReadOnlyList<PlayedMove> Moves { get; }
    public Board Board { get; private set; }
    public int Index { get; private set; }

    public void Seek(int index)
    {
        Index = Math.Clamp(index, 0, Moves.Count);
        Board = BoardTimeline.Replay(_record, Index).Board;
    }
}
