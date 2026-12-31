using System.Net.WebSockets;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Net.Protocol.Transport;

/// <summary>Connects to a host over WebSocket, both on LAN and through a tunnel.</summary>
public sealed class WebSocketConnectionProvider(ILogger<WebSocketConnectionProvider> logger) : IConnectionProvider
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);
    private const string UnreachableMessage =
        "Could not reach the game. Check that your friend is still waiting, or ask for a new invite.";

    public async Task<IConnection> ConnectAsync(Uri endpoint, CancellationToken cancellationToken)
    {
        var socket = new ClientWebSocket();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ConnectTimeout);

        try
        {
            await socket.ConnectAsync(endpoint, timeout.Token);
            return new WebSocketConnection(socket, ProtocolLimits.MaxHostMessageBytes, logger);
        }
        catch (Exception exception) when (exception is WebSocketException or OperationCanceledException)
        {
            socket.Dispose();
            cancellationToken.ThrowIfCancellationRequested();

            logger.LogInformation("Could not connect to {Host}: {Reason}", endpoint.Host, exception.Message);
            throw new ConnectionException(UnreachableMessage, exception);
        }
    }
}
