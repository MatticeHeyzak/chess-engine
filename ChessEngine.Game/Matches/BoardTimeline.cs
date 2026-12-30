using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Matches;

/// <summary>A move together with what it captured, so captured pieces can be shown.</summary>
public readonly record struct PlayedMove(Move Move, int Captured);

/// <summary>A board plus the moves that led to it; used by live games, network mirrors and replay.</summary>
public sealed class BoardTimeline(string startFen)
{
    private readonly List<PlayedMove> _moves = [];

    public Board Board { get; } = Fen.Parse(startFen);
    public IReadOnlyList<PlayedMove> Moves => _moves;
    public Move LastMove => _moves.Count > 0 ? _moves[^1].Move : Move.Null;

    public static BoardTimeline Replay(GameRecord record, int plyCount)
        => Replay(record.StartFen, record.Moves.Take(plyCount));

    public static BoardTimeline Replay(string startFen, IEnumerable<MoveRecord> moves)
    {
        var timeline = new BoardTimeline(startFen);
        foreach (var record in moves)
        {
            if (!UciNotation.TryFindLegalMove(timeline.Board, record.Uci, out var move))
                throw new InvalidDataException($"The game contains an illegal move at ply {record.Ply}.");

            timeline.Apply(move);
        }

        return timeline;
    }

    /// <summary>Plays a move that the caller has already verified to be legal.</summary>
    public void Apply(Move move)
    {
        var captured = move.IsEnPassant
            ? Piece.MakePiece(Board.SideToMove ^ 1, Piece.Pawn)
            : Board.PieceAt(move.To);

        Board.MakeMove(move);
        _moves.Add(new PlayedMove(move, captured));
    }
}
