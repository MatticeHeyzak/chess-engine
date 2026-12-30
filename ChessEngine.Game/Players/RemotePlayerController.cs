using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Players;

/// <summary>A move received from another machine, with the network delay to compensate.</summary>
public readonly record struct RemoteMove(int Ply, string Uci, TimeSpan Lag);

public sealed class RemotePlayerController(Seat seat) : IPlayerController
{
    private readonly Queue<RemoteMove> _inbox = new();

    public event Action<RemoteMove, MoveRejection>? Rejected;

    public Seat Seat => seat;

    public void Receive(RemoteMove move) => _inbox.Enqueue(move);

    public void Update(IMoveTarget target)
    {
        while (_inbox.TryDequeue(out var move))
        {
            var rejection = target.Submit(seat, move.Ply, move.Uci, move.Lag);
            if (rejection != MoveRejection.None)
                Rejected?.Invoke(move, rejection);
        }
    }

    public void Dispose() => _inbox.Clear();
}
