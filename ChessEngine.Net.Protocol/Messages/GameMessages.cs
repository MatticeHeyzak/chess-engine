using System.Text.RegularExpressions;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Net.Protocol.Messages;

/// <summary>A client's wish to move. It carries intent only, never state.</summary>
public sealed partial record MoveSubmit(int Ply, string Uci) : IMessage
{
    public bool IsValid() => Ply is > 0 and <= ProtocolLimits.MaxPly && UciPattern().IsMatch(Uci);

    [GeneratedRegex(@"^[a-h][1-8][a-h][1-8][qrbn]?\z", RegexOptions.CultureInvariant)]
    private static partial Regex UciPattern();
}

/// <summary>A move the host accepted and played.</summary>
public sealed record MoveApplied(
    int Ply,
    string Uci,
    ulong HashAfter,
    ClockTimes? Clocks,
    Seat Turn,
    long SpentMs,
    long ServerTimeUtcMs) : IMessage;

/// <summary>A move the host refused, so the client can roll back.</summary>
public sealed record MoveRejected(int Ply, string Uci, MoveRejection Reason) : IMessage;

/// <summary>Periodic correction for the clocks a client displays.</summary>
public sealed record ClockSync(ClockTimes Clocks, Seat Turn, bool IsRunning, long ServerTimeUtcMs) : ITransientMessage;

/// <summary>The host's final verdict</summary>
public sealed record GameEnded(GameResult Result, ClockTimes? Clocks) : IMessage;

/// <summary>What is being offered.</summary>
public enum OfferKind
{
    Draw,
    Takeback,
    Rematch
}

/// <summary>The step of an offer</summary>
public enum OfferAction
{
    Offer,
    Accept,
    Decline
}

/// <summary>An offer or its answer. The host overwrites <see cref="From"/>, so it cannot be spoofed.</summary>
public sealed record Offer(OfferKind Kind, OfferAction Action, Seat From) : IMessage
{
    public bool IsValid() => Enum.IsDefined(Kind) && Enum.IsDefined(Action) && Enum.IsDefined(From);
}

/// <summary>The sender gives up the game.</summary>
public sealed record Resign : IMessage;

/// <summary>Asks for the full game, typically after the board hashes disagree.</summary>
public sealed record SnapshotRequest : IMessage;

/// <summary>Everything needed to rebuild a client's view of the game.</summary>
public sealed record Snapshot(
    GameRecord Record,
    Seat YourSeat,
    ClockTimes? Clocks,
    Seat Turn,
    bool IsPaused) : ITransientMessage;
