using ChessEngine.Game.Records;
using ChessEngine.Game.Storage;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Play;

/// <summary>Saves games in the background, one at a time, and reports how it went.</summary>
public sealed class GameArchive(IGameRecordStore store, ILogger<GameArchive> logger)
{
    private Task _lastSave = Task.CompletedTask;
    private volatile string _status = "";

    public string Status => _status;

    public void Save(GameRecord record)
    {
        _status = "Saving...";
        _lastSave = SaveAfterAsync(_lastSave, record);
    }

    /// <summary>Waits for pending saves before the application exits.</summary>
    public Task FlushAsync() => _lastSave;

    private async Task SaveAfterAsync(Task previous, GameRecord record)
    {
        await previous;
        try
        {
            await Task.Run(() => store.SaveAsync(record, CancellationToken.None));
            _status = "Game saved to your games folder";
        }
        catch (GameStoreException exception)
        {
            logger.LogError(exception, "Saving a game failed.");
            _status = exception.Message;
        }
    }
}
