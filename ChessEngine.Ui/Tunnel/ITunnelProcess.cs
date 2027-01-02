namespace ChessEngine.Ui.Tunnel;

/// <summary>The visible stages of opening a tunnel.</summary>
public enum TunnelStep
{
    Downloading,
    Connecting
}

/// <summary>Progress shown while the tunnel is being prepared.</summary>
public readonly record struct TunnelProgress(TunnelStep Step, int Percent);

/// <summary>A helper process that exposes a local port on the internet. Each instance is used once.</summary>
public interface ITunnelProcess : IAsyncDisposable
{
    /// <summary>Completes when the helper stops</summary>
    Task Exited { get; }

    /// <returns>The public address of the tunnel.</returns>
    Task<Uri> OpenAsync(int localPort, IProgress<TunnelProgress> progress, CancellationToken cancellationToken);
}

/// <summary>A tunnel failure with a message that can be shown to the player.</summary>
public sealed class TunnelException(string message, Exception? inner = null) : Exception(message, inner);
