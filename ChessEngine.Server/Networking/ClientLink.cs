using System.Threading.Channels;
using ChessEngine.Net.Protocol.Transport;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Server.Networking;

/// <summary>Queues outgoing frames, so a slow client never stalls the game loop.</summary>
internal sealed class ClientLink : IAsyncDisposable
{
    private const int Capacity = 256;
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(10);

    private readonly Channel<string> _outbox = Channel.CreateBounded<string>(Capacity);
    private readonly ILogger _logger;
    private readonly Task _pump;

    public ClientLink(IConnection connection, ILogger logger)
    {
        Connection = connection;
        _logger = logger;
        _pump = PumpAsync();
    }

    public IConnection Connection { get; }

    public void Post(string frame)
    {
        // A full queue means the client stopped reading.
        if (!_outbox.Writer.TryWrite(frame))
            Close();
    }

    /// <summary>Sends what is queued, then closes the connection.</summary>
    public void Close() => _outbox.Writer.TryComplete();

    public async ValueTask DisposeAsync()
    {
        Close();
        await _pump;
    }

    private async Task PumpAsync()
    {
        try
        {
            await foreach (var frame in _outbox.Reader.ReadAllAsync())
            {
                using var timeout = new CancellationTokenSource(SendTimeout);
                await Connection.SendAsync(frame, timeout.Token);
            }
        }
        catch (Exception exception) when (exception is ConnectionException or OperationCanceledException)
        {
            _logger.LogInformation("Could not send to a client: {Reason}", exception.Message);
        }
        finally
        {
            await Connection.DisposeAsync();
        }
    }
}
