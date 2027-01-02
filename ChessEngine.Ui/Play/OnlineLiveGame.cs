using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Players;
using ChessEngine.Game.Records;
using ChessEngine.Ui.Online;

namespace ChessEngine.Ui.Play;

/// <summary>Presents the mirrored online game to the screens.</summary>
public sealed class OnlineLiveGame(OnlineGame game) : ILiveGame
{
    private readonly LocalHumanController _human = new(game.MySeat);

    public bool IsOnline => true;
    public Seat LocalSeat => game.MySeat;
    public Board Board => game.Board;
    public IReadOnlyList<PlayedMove> PlayedMoves => game.PlayedMoves;
    public GameResult? Result => game.Result;
    public bool CanMove => game.IsAcceptingMoves(game.MySeat);

    public TimeSpan? Remaining(Seat seat) => game.Remaining(seat);

    public void Choose(Move move) => _human.Choose(move);

    public void Update() => _human.Update(game);

    public GameRecord ToRecord() => game.ToRecord();

    public void Dispose() => _human.Dispose();
}
