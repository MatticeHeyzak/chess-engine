namespace ChessEngine.Game.Records;

/// <summary>What is making the moves for a seat.</summary>
public enum PlayerKind
{
    Human,
    Engine,
    Remote
}

/// <summary>Identifies a player inside a saved game.</summary>
public sealed record PlayerInfo(string Name, PlayerKind Kind, string PlayerId, string? EngineId = null);
