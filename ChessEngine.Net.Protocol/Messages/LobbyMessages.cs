using ChessEngine.Game.Records;

namespace ChessEngine.Net.Protocol.Messages;

/// <summary>One occupant of the lobby.</summary>
public sealed record LobbyPlayer(string Name, Seat Seat, bool IsReady, bool IsHost);

/// <summary>The whole lobby, sent on every change so clients never merge partial state.</summary>
public sealed record LobbyUpdate(
    IReadOnlyList<LobbyPlayer> Players, TimeControl? TimeControl, string StartFen) : ITransientMessage;

/// <summary>A client's ready toggle.</summary>
public sealed record LobbyReady(bool IsReady) : IMessage;

/// <summary>Starts a game, including a rematch.</summary>
public sealed record GameStart(GameRecord Record, Seat YourSeat) : IMessage;
