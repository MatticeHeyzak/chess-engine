using ChessEngine.Game.Records;

namespace ChessEngine.Game.Storage;

/// <summary>Persists finished games.</summary>
public interface IGameRecordStore
{
    /// <summary>The path of the saved file.</summary>
    Task<string> SaveAsync(GameRecord record, CancellationToken cancellationToken);

    Task<GameRecord> LoadAsync(string path, CancellationToken cancellationToken);
}

/// <summary>A storage failure with a message that can be shown to the player.</summary>
public sealed class GameStoreException(string message, Exception? inner = null) : Exception(message, inner);
