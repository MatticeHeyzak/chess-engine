using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Server.Rooms;

/// <summary>Pings players to measure delay and to notice silent disconnects.</summary>
internal sealed class Heartbeat(TimeProvider time)
{
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan SilenceLimit = TimeSpan.FromSeconds(10);

    public void Tick(Roster roster)
    {
        foreach (var slot in roster.Slots.Where(slot => slot.Link is not null))
        {
            if (time.GetElapsedTime(slot.LastHeardAt) > SilenceLimit)
                slot.Link!.Close();
            else if (time.GetElapsedTime(slot.PingSentAt) >= PingInterval)
                SendPing(slot);
        }
    }

    public void Receive(PlayerSlot slot, Pong pong)
    {
        if (pong.Id == slot.PingId)
            slot.RoundTrip = time.GetElapsedTime(slot.PingSentAt);
    }

    private void SendPing(PlayerSlot slot)
    {
        slot.PingSentAt = time.GetTimestamp();
        var lastRoundTripMs = (int?)slot.RoundTrip?.TotalMilliseconds;
        slot.Send(new Ping(++slot.PingId, lastRoundTripMs));
    }
}
