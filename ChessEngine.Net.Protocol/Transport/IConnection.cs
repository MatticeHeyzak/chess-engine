namespace ChessEngine.Net.Protocol.Transport;

/// <summary>A two-way text channel, so the transport can be replaced or faked.</summary>
public interface IConnection : IAsyncDisposable
{
    /// <summary>Completes once the connection is no longer usable.</summary>
    Task Closed { get; }

    ValueTask SendAsync(string frame, CancellationToken cancellationToken);

    /// <summary>Yields frames until the connection closes.</summary>
    IAsyncEnumerable<string> ReceiveAllAsync(CancellationToken cancellationToken);
}

/// <summary>Opens connections to a host.</summary>
public interface IConnectionProvider
{
    Task<IConnection> ConnectAsync(Uri endpoint, CancellationToken cancellationToken);
}

/// <summary>A network failure with a message that can be shown to the player.</summary>
public sealed class ConnectionException(string message, Exception? inner = null) : Exception(message, inner);
