using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Players;

/// <summary>Supplies the moves for one seat, whatever their source.</summary>
public interface IPlayerController : IDisposable
{
    Seat Seat { get; }

    /// <summary>Called regularly by the thread that owns the target.</summary>
    void Update(IMoveTarget target);
}
