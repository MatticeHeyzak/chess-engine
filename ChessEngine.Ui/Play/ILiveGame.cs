using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Ui.Play;

/// <summary>The game on screen, so renderers need not care whether it is local or online.</summary>
public interface ILiveGame : IDisposable
{
    bool IsOnline { get; }
    Seat LocalSeat { get; }
    Board Board { get; }
    IReadOnlyList<PlayedMove> PlayedMoves { get; }
    GameResult? Result { get; }
    bool CanMove { get; }

    TimeSpan? Remaining(Seat seat);
    void Choose(Move move);
    void Update();
    GameRecord ToRecord();
}
