namespace ChessEngine.Game.Records;

/// <summary>Turns a result into the words shown to players.</summary>
public static class ResultText
{
    public static string Title(GameResult result) => result.Outcome switch
    {
        GameOutcome.WhiteWins => "White wins",
        GameOutcome.BlackWins => "Black wins",
        GameOutcome.Draw => "Draw",
        _ => "No result"
    };

    public static string Reason(GameResult result) => result.Reason switch
    {
        GameEndReason.Checkmate => "Checkmate",
        GameEndReason.Stalemate => "Stalemate",
        GameEndReason.InsufficientMaterial => "Insufficient material",
        GameEndReason.ThreefoldRepetition => "Threefold repetition",
        GameEndReason.FiftyMoveRule => "Fifty-move rule",
        GameEndReason.Timeout => "Time ran out",
        GameEndReason.Resignation => "Resignation",
        GameEndReason.Agreement => "Draw agreed",
        GameEndReason.DisconnectClaim => "Opponent disconnected",
        GameEndReason.Aborted => "Game aborted",
        _ => "Game abandoned"
    };
}
