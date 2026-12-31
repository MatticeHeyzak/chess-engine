using System.Buffers;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Net.Protocol.Transport;

/// <summary>Adapts a WebSocket, client or server side, to <see cref="IConnection"/>.</summary>
public sealed class WebSocketConnection(WebSocket socket, int maxInboundBytes, ILogger logger) : IConnection
{
    private const int ChunkBytes = 4096;
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _isDisposed;

    public Task Closed => _closed.Task;

    public async ValueTask SendAsync(string frame, CancellationToken cancellationToken)
    {
        await _sendGate.WaitAsync(cancellationToken);
        try
        {
            var bytes = Encoding.UTF8.GetBytes(frame);
            await socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken);
        }
        catch (Exception exception) when (exception is WebSocketException or ObjectDisposedException)
        {
            _closed.TrySetResult();
            throw new ConnectionException("The connection was lost.", exception);
        }
        finally
        {
            _sendGate.Release();
        }
    }

    public async IAsyncEnumerable<string> ReceiveAllAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (await ReadFrameAsync(cancellationToken) is { } frame)
            yield return frame;

        _closed.TrySetResult();
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 1)
            return;

        await CloseGracefullyAsync();
        socket.Dispose();
        _closed.TrySetResult();
    }

    private async Task<string?> ReadFrameAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await AssembleFrameAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is WebSocketException or ObjectDisposedException)
        {
            logger.LogInformation("The connection dropped: {Reason}", exception.Message);
            return null;
        }
    }

    private async Task<string?> AssembleFrameAsync(CancellationToken cancellationToken)
    {
        var buffer = new ArrayBufferWriter<byte>(ChunkBytes);
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer.GetMemory(ChunkBytes), cancellationToken);
            if (result.MessageType != WebSocketMessageType.Text)
                return null;

            buffer.Advance(result.Count);
            if (buffer.WrittenCount > maxInboundBytes)
            {
                logger.LogWarning("Closing a connection that sent an oversized message.");
                return null;
            }

            if (result.EndOfMessage)
                return Encoding.UTF8.GetString(buffer.WrittenSpan);
        }
    }

    private async Task CloseGracefullyAsync()
    {
        using var timeout = new CancellationTokenSource(CloseTimeout);
        try
        {
            await _sendGate.WaitAsync(timeout.Token);
            try
            {
                if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token);
            }
            finally
            {
                _sendGate.Release();
            }
        }
        catch (Exception exception) when (exception is WebSocketException
                                              or OperationCanceledException or ObjectDisposedException)
        {
            logger.LogDebug(exception, "The connection could not be closed cleanly.");
        }
    }
}
