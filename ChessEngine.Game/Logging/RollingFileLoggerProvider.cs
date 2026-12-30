using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Game.Logging;

/// <summary>Where the log is written and when it rolls over.</summary>
public sealed record RollingFileOptions(string Directory, string FileName)
{
    private const long DefaultMaxBytes = 1_000_000;
    private const int DefaultMaxFiles = 3;

    public long MaxBytes { get; init; } = DefaultMaxBytes;
    public int MaxFiles { get; init; } = DefaultMaxFiles;
}

/// <summary>A small rolling file log, so players can send diagnostics without extra dependencies.</summary>
public sealed class RollingFileLoggerProvider(RollingFileOptions options, TimeProvider time) : ILoggerProvider
{
    private readonly Lock _gate = new();

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName, Write);

    public void Dispose() { }

    private void Write(string message)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(options.Directory);
                RollIfFull();
                File.AppendAllText(PathOf(0), $"{time.GetUtcNow():O} {message}{Environment.NewLine}");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Logging must never stop the game; the debugger output is the last resort.
                Trace.TraceWarning($"Could not write the log: {exception.Message}");
            }
        }
    }

    private void RollIfFull()
    {
        var current = new FileInfo(PathOf(0));
        if (!current.Exists || current.Length < options.MaxBytes)
            return;

        for (var index = options.MaxFiles - 1; index > 0; index--)
        {
            if (File.Exists(PathOf(index - 1)))
                File.Move(PathOf(index - 1), PathOf(index), overwrite: true);
        }
    }

    private string PathOf(int index)
    {
        var name = index == 0 ? options.FileName : $"{options.FileName}.{index}";
        return Path.Combine(options.Directory, name);
    }

    private sealed class FileLogger(string category, Action<string> write) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Information and < LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            var details = exception is null ? "" : $"{Environment.NewLine}{exception}";
            write($"[{logLevel}] {category}: {formatter(state, exception)}{details}");
        }
    }
}
