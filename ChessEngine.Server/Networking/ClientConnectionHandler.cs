using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Serialization;
using ChessEngine.Net.Protocol.Transport;
using ChessEngine.Server.Rooms;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;


namespace ChessEngine.Server.Networking;

/// <summary>Serves one socket: waits for the greeting, then forwards frames to the room.</summary>
internal sealed class ClientConnectionHandler(
    GameRoom room, Func<HttpContext, bool> needsToken, TimeProvider time, ILogger logger)
{
    private static readonly TimeSpan HelloTimeout = TimeSpan.FromSeconds(10);
    private const string OriginHeader = "Origin";

    public async Task HandleAsync(HttpContext context)
    {
        // Only browsers send an Origin header, and no web page has business here.
        if (!context.WebSockets.IsWebSocketRequest || context.Request.Headers.ContainsKey(OriginHeader))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        var socket = await context.WebSockets.AcceptWebSocketAsync();
        var connection = new WebSocketConnection(socket, ProtocolLimits.MaxClientMessageBytes, logger);
        await using var link = new ClientLink(connection, logger);

        try
        {
            await ServeAsync(link, needsToken(context), context.RequestAborted);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("A client connection was cancelled or timed out.");
        }
    }

    private async Task ServeAsync(ClientLink link, bool requiresToken, CancellationToken aborted)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(aborted);
        deadline.CancelAfter(HelloTimeout);
        await using var frames = link.Connection.ReceiveAllAsync(deadline.Token).GetAsyncEnumerator(deadline.Token);

        if (!await frames.MoveNextAsync() || !await JoinAsync(link, frames.Current, requiresToken, aborted))
            return;

        deadline.CancelAfter(Timeout.InfiniteTimeSpan);
        await ForwardAsync(link, frames);
    }

    private async Task<bool> JoinAsync(
        ClientLink link, string frame, bool requiresToken, CancellationToken aborted)
    {
        var decoded = MessageCodec.Decode(frame, ProtocolLimits.MaxClientMessageBytes);
        if (decoded.Message is not Hello hello)
        {
            Refuse(link, decoded.Error == DecodeError.UnsupportedVersion
                ? RejectReason.UnsupportedVersion
                : RejectReason.InvalidMessage);
            return false;
        }

        var accepted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        room.Post(new JoinRequested(link, hello, requiresToken, accepted));
        return await accepted.Task.WaitAsync(aborted);
    }

    private async Task ForwardAsync(ClientLink link, IAsyncEnumerator<string> frames)
    {
        var limiter = new MessageRateLimiter(time);
        try
        {
            while (await frames.MoveNextAsync())
            {
                if (!limiter.TryAcquire())
                {
                    Refuse(link, RejectReason.RateLimited);
                    break;
                }

                room.Post(new FrameReceived(link, frames.Current));
            }
        }
        finally
        {
            room.Post(new LinkClosed(link));
        }
    }

    private static void Refuse(ClientLink link, RejectReason reason)
        => link.Post(MessageCodec.Encode(new Reject(reason, ProtocolLimits.Version), 0, 0));
}
