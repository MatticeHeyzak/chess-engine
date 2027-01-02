using System.Text.Json;
using ChessEngine.Game.Records;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Game.Storage;

/// <summary>Stores each game as one JSON file.</summary>
public sealed class JsonGameRecordStore(string directory, ILogger<JsonGameRecordStore> logger) : IGameRecordStore
{
    public async Task<string> SaveAsync(GameRecord record, CancellationToken cancellationToken)
    {
        var path = Path.Combine(directory, $"{record.StartedAtUtc:yyyyMMdd-HHmmss}-{record.Id:N}.json");
        try
        {
            await WriteAsync(path, record, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new GameStoreException("The game could not be saved. Check disk space and try again.", exception);
        }

        logger.LogInformation("Saved game {GameId}.", record.Id);
        return path;
    }

    public async Task<GameRecord> LoadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            var record = await JsonSerializer.DeserializeAsync(
                stream, GameJsonContext.Default.GameRecord, cancellationToken);

            return record is { Schema: GameRecord.CurrentSchema }
                ? record
                : throw new GameStoreException("The saved game uses an unsupported format.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new GameStoreException("The saved game could not be read.", exception);
        }
    }

    // Writing to a temporary file first means a crash cannot leave a half-written game.
    private async Task WriteAsync(string path, GameRecord record, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);
        var temporaryPath = $"{path}.{Environment.ProcessId}.tmp";

        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(
                stream, record, GameJsonContext.Default.GameRecord, cancellationToken);
        }

        File.Move(temporaryPath, path, overwrite: true);
    }
}
