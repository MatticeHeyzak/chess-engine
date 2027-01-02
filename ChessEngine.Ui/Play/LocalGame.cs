using ChessEngine.Core.BoardState;
using ChessEngine.Core.Main;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Players;
using ChessEngine.Game.Records;

namespace ChessEngine.Ui.Play;

/// <summary>A game against the engine, with the match running in this process.</summary>
public sealed class LocalGame : ILiveGame
{
    private readonly GameMatch _match;
    private readonly LocalHumanController _human;
    private readonly IPlayerController _engine;

    public LocalGame(GameMatch match, Seat humanSeat, IPlayerController engine)
    {
        _match = match;
        _human = new LocalHumanController(humanSeat);
        _engine = engine;
        _match.Start();
    }

    public bool IsOnline => false;
    public Seat LocalSeat => _human.Seat;
    public Board Board => _match.Board;
    public IReadOnlyList<PlayedMove> PlayedMoves => _match.PlayedMoves;
    public GameResult? Result => _match.Result;
    public bool CanMove => _match.IsAcceptingMoves(LocalSeat);

    public TimeSpan? Remaining(Seat seat) => _match.Remaining(seat);

    public void Choose(Move move) => _human.Choose(move);

    public void Update()
    {
        _human.Update(_match);
        _engine.Update(_match);
        _match.CheckFlag();
    }

    public GameRecord ToRecord() => _match.ToRecord();

    public void Dispose()
    {
        _human.Dispose();
        _engine.Dispose();
    }
}
