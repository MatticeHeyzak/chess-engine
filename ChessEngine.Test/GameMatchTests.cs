using ChessEngine.Core.BoardState;
using ChessEngine.Game.Matches;
using ChessEngine.Game.Records;

namespace ChessEngine.Test;

public class GameMatchTests
{
    [Fact]
    public void LegalMoveIsRecordedWithItsHash()
    {
        var match = TestMatch.Start();

        match.Play("e2e4");

        var move = Assert.Single(match.ToRecord().Moves);
        Assert.Equal("e2e4", move.Uci);
        Assert.Equal(match.Board.Hash, move.HashAfter);
    }

    [Theory]
    [InlineData(Seat.White, 1, "e2e5", MoveRejection.IllegalMove)]
    [InlineData(Seat.Black, 1, "e7e5", MoveRejection.NotYourTurn)]
    [InlineData(Seat.White, 2, "e2e4", MoveRejection.WrongPly)]
    public void BadSubmissionLeavesTheBoardUntouched(Seat seat, int ply, string uci, MoveRejection expected)
    {
        var match = TestMatch.Start();
        var before = match.Board.Hash;

        var rejection = match.Submit(seat, ply, uci);

        Assert.Equal(expected, rejection);
        Assert.Equal(before, match.Board.Hash);
    }

    [Fact]
    public void CheckmateEndsTheMatch()
    {
        var match = TestMatch.Start();

        match.Play("f2f3", "e7e5", "g2g4", "d8h4");

        Assert.Equal(new GameResult(GameOutcome.BlackWins, GameEndReason.Checkmate, 4), match.Result);
        Assert.Equal(MoveRejection.NotRunning, match.Submit(Seat.White, 5, "a2a3"));
    }

    [Theory]
    [InlineData("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1", GameEndReason.Stalemate)]
    [InlineData("4k3/8/8/8/8/8/8/4K3 w - - 0 1", GameEndReason.InsufficientMaterial)]
    public void DeadPositionIsDrawnAtTheStart(string fen, GameEndReason reason)
    {
        var match = TestMatch.Start(fen);

        Assert.Equal(new GameResult(GameOutcome.Draw, reason, 0), match.Result);
    }

    [Fact]
    public void ThirdRepetitionIsADraw()
    {
        var match = TestMatch.Start();

        match.Play("g1f3", "g8f6", "f3g1", "f6g8", "g1f3", "g8f6", "f3g1", "f6g8");

        Assert.Equal(GameEndReason.ThreefoldRepetition, match.Result?.Reason);
    }

    [Fact]
    public void FiftyQuietMovesAreADraw()
    {
        var match = TestMatch.Start("4k3/8/8/8/8/8/8/R3K3 w - - 99 80");

        match.Play("a1a2");

        Assert.Equal(GameEndReason.FiftyMoveRule, match.Result?.Reason);
    }

    [Fact]
    public void ResignationGivesTheOpponentTheWin()
    {
        var match = TestMatch.Start();

        match.Resign(Seat.White);

        Assert.Equal(GameOutcome.BlackWins, match.Result?.Outcome);
        Assert.Throws<InvalidOperationException>(match.AgreeDraw);
    }

    [Fact]
    public void TakebackRemovesTheRequestersMoveAndTheReply()
    {
        var match = TestMatch.Start();
        match.Play("e2e4", "e7e5");

        var accepted = match.TryTakeback(Seat.White);

        Assert.True(accepted);
        Assert.Empty(match.ToRecord().Moves);
        Assert.Equal(Fen.Parse(Fen.StartPosition).Hash, match.Board.Hash);
    }

    [Fact]
    public void PausedMatchRefusesMoves()
    {
        var match = TestMatch.Start();

        match.Pause();

        Assert.Equal(MoveRejection.NotRunning, match.Submit(Seat.White, 1, "e2e4"));
    }
}
