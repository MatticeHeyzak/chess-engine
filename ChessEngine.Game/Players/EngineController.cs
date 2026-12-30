using ChessEngine.Core.BoardState;
using ChessEngine.Core.MoveGen;
using ChessEngine.Core.Search;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Game.Players;

/// <summary>Lets the engine play a seat by searching on a background thread</summary>
public sealed class EngineController(Seat seat, TimeSpan thinkTime, ILogger<EngineController> logger)
    : IPlayerController
{
    private const int TranspositionTableMegabytes = 64;

    private readonly TranspositionTable _table = new(TranspositionTableMegabytes);
    private PendingSearch? _pending;
    private bool _failed;

    public Seat Seat => seat;
    public bool IsThinking => _pending is not null;

    public void Update(IMoveTarget target)
    {
        if (_pending is null)
            StartSearchIfMyTurn(target);
        else if (_pending.Task.IsCompleted)
            CompleteSearch(target, _pending);
    }

    public void Dispose() => _pending?.Searcher.Stop();

    private void StartSearchIfMyTurn(IMoveTarget target)
    {
        if (_failed || !target.IsAcceptingMoves(seat) || !HasLegalMove(target.Board))
            return;

        var searcher = new Searcher(target.Board.Clone(), _table);
        var limits = new SearchLimits(TimeMs: (int)thinkTime.TotalMilliseconds);
        var task = Task.Run(() => searcher.Search(limits));
        _pending = new PendingSearch(searcher, task, target.Board.Hash, target.NextPly);
    }

    private void CompleteSearch(IMoveTarget target, PendingSearch search)
    {
        _pending = null;

        if (search.Task.IsFaulted)
        {
            _failed = true;
            logger.LogError(search.Task.Exception, "The engine search failed");
            return;
        }

        var best = search.Task.Result.BestMove;
        if (!best.IsNull && IsStillCurrent(target, search))
            target.Submit(seat, search.Ply, best.ToString());
    }

    private bool IsStillCurrent(IMoveTarget target, PendingSearch search)
        => target.IsAcceptingMoves(seat) && target.NextPly == search.Ply && target.Board.Hash == search.Hash;

    private static bool HasLegalMove(Board board)
    {
        var list = new MoveList();
        MoveGenerator.Generate(board, ref list);
        return list.Count > 0;
    }

    private sealed record PendingSearch(Searcher Searcher, Task<SearchResult> Task, ulong Hash, int Ply);
}
