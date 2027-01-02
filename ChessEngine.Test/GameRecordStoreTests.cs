using ChessEngine.Game.Matches;
using ChessEngine.Game.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChessEngine.Test;

public sealed class GameRecordStoreTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("chess-tests").FullName;

    [Fact]
    public async Task SavedGameLoadsAndReplaysToTheSamePosition()
    {
        var match = TestMatch.Start();
        match.Play("e2e4", "d7d5", "e4d5");
        var store = new JsonGameRecordStore(_directory, NullLogger<JsonGameRecordStore>.Instance);

        var path = await store.SaveAsync(match.ToRecord(), CancellationToken.None);
        var loaded = await store.LoadAsync(path, CancellationToken.None);

        var replayed = BoardTimeline.Replay(loaded, loaded.Moves.Count);
        Assert.Equal(match.Board.Hash, replayed.Board.Hash);
        Assert.Equal(match.ToRecord().Moves, loaded.Moves);
        Assert.Contains("\"tUtcMs\"", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task CorruptFileGivesAReadableError()
    {
        var path = Path.Combine(_directory, "broken.json");
        await File.WriteAllTextAsync(path, "{ nope");
        var store = new JsonGameRecordStore(_directory, NullLogger<JsonGameRecordStore>.Instance);

        await Assert.ThrowsAsync<GameStoreException>(() => store.LoadAsync(path, CancellationToken.None));
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
