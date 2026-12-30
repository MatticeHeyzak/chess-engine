namespace ChessEngine.Game.Records;

/// <summary>Who won, if anyone.</summary>
public enum GameOutcome
{
    WhiteWins,
    BlackWins,
    Draw,
    Undecided
}

/// <summary>Why a game ended.</summary>
public enum GameEndReason
{
    Checkmate,
    Stalemate,
    InsufficientMaterial,
    ThreefoldRepetition,
    FiftyMoveRule,
    Timeout,
    Resignation,
    Agreement,
    DisconnectClaim,
    Aborted,
    Abandoned
}

/// <summary>The final verdict as stored ina saved game.</summary>
public sealed record GameResult(GameOutcome Outcome, GameEndReason Reason, int PlyAtEnd);
