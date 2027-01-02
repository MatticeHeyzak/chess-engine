using ChessEngine.Game.Matches;
using ChessEngine.Net.Protocol.Messages;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Server.Rooms;

/// <summary>Applies the disconnect rules: pause, grace period and the final decision.</summary>
internal sealed class AbsenceMonitor(RoomState room, ILogger logger)
{
    private static readonly TimeSpan PresenceInterval = TimeSpan.FromSeconds(1);

    public void PlayerLeft(PlayerSlot slot)
    {
        slot.Detach(room.Time.GetTimestamp());
        logger.LogInformation("The {Seat} player disconnected.", slot.Seat);

        if (room.Game is null && !slot.IsHost)
        {
            room.Roster.Remove(slot);
            room.RosterChanged();
            return;
        }

        PauseIfUntimed();
        Report(slot, PresenceState.Reconnecting);
    }

    public void PlayerReturned(PlayerSlot slot)
    {
        if (room.Game?.Match is { Phase: MatchPhase.Paused } match && room.Roster.Slots.All(IsPresent))
            match.Resume();

        Report(slot, PresenceState.Connected);

        // Updates sent while this player was away were lost, so repeat where the opponent stands.
        if (room.Roster.OpponentOf(slot) is { } opponent)
            Report(opponent, StateOf(opponent));
    }

    private static PresenceState StateOf(PlayerSlot slot) => slot switch
    {
        { AbsentSince: null } => PresenceState.Connected,
        { IsGraceExpired: true } => PresenceState.GraceExpired,
        _ => PresenceState.Reconnecting
    };

    public void Tick()
    {
        if (room.Game is not { IsOver: false })
            return;

        foreach (var slot in room.Roster.Slots.Where(slot => slot.AbsentSince is not null).ToArray())
            TickAbsent(slot);
    }

    public void Resolve(AbsenceDecision decision)
    {
        var absent = room.Roster.Slots.FirstOrDefault(slot => slot.IsGraceExpired);
        if (absent is null || room.Game is not { IsOver: false } game)
            return;

        switch (decision)
        {
            case AbsenceDecision.Wait:
                absent.AbsentSince = room.Time.GetTimestamp();
                absent.IsGraceExpired = false;
                break;
            case AbsenceDecision.ClaimWin:
                game.Match.ClaimWin(room.Roster.OpponentOf(absent)!.Seat);
                break;
            default:
                game.Match.Abort();
                break;
        }
    }

    private void TickAbsent(PlayerSlot slot)
    {
        if (slot.IsGraceExpired)
            return;

        if (GraceLeft(slot) > TimeSpan.Zero)
        {
            if (room.Time.GetElapsedTime(slot.PresenceSentAt) >= PresenceInterval)
                Report(slot, PresenceState.Reconnecting);
            return;
        }

        slot.IsGraceExpired = true;
        Report(slot, PresenceState.GraceExpired);

        if (room.Settings.OnGraceExpired is { } decision)
            Resolve(decision);
    }

    // A timed game keeps running, so disconnecting cannot be used to stop the clock.
    private void PauseIfUntimed()
    {
        if (room.Settings.TimeControl is null && room.Game?.Match is { Phase: MatchPhase.Running } match)
            match.Pause();
    }

    private void Report(PlayerSlot subject, PresenceState state)
    {
        subject.PresenceSentAt = room.Time.GetTimestamp();
        var left = state == PresenceState.Reconnecting && room.Game is { IsOver: false }
            ? GraceLeft(subject)
            : TimeSpan.Zero;

        var message = new Presence(subject.Seat, state, (long)left.TotalMilliseconds);
        room.Roster.OpponentOf(subject)?.Send(message);
    }

    private TimeSpan GraceLeft(PlayerSlot slot)
    {
        if (slot.AbsentSince is not { } since)
            return TimeSpan.Zero;

        var left = room.Settings.GracePeriod - room.Time.GetElapsedTime(since);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    private static bool IsPresent(PlayerSlot slot) => slot.Link is not null;
}
