using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Security;
using ChessEngine.Server.Networking;

namespace ChessEngine.Server.Rooms;

/// <summary>The players currently holding a seat.</summary>
internal sealed class Roster
{
    private readonly List<PlayerSlot> _slots = [];

    public IReadOnlyList<PlayerSlot> Slots => _slots;

    public void Add(PlayerSlot slot) => _slots.Add(slot);

    public void Remove(PlayerSlot slot) => _slots.Remove(slot);

    public PlayerSlot At(Seat seat) => _slots.First(slot => slot.Seat == seat);

    public PlayerSlot? OpponentOf(PlayerSlot player) => _slots.FirstOrDefault(slot => slot != player);

    public PlayerSlot? Find(ClientLink link) => _slots.FirstOrDefault(slot => slot.Link == link);

    public PlayerSlot? FindByResumeToken(string token)
        => _slots.FirstOrDefault(slot => Secrets.Matches(token, slot.ResumeToken));

    public void Broadcast(IMessage message)
    {
        foreach (var slot in _slots)
            slot.Send(message);
    }
}
