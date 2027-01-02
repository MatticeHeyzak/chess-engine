using System.Threading.Channels;
using ChessEngine.Net.Protocol.Invites;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Serialization;
using ChessEngine.Net.Protocol.Transport;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Online.Client;

/// <summary>Keeps a connection to the host alive in the background, reconnecting when it drops.</summary>
public sealed class ClientSession : IAsyncDisposable
{
    private static readonly TimeSpan SilenceLimit = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(2);

    private readonly JoinTarget _target;
    private readonly IConnectionProvider _provider;
    private readonly TimeProvider _time;
    private readonly ILogger<ClientSession> _logger;
    private readonly ClientProtocolState _protocol;
    private readonly ConnectionStateMachine _machine = new(new ReconnectPolicy());
    private readonly Channel<ClientEvent> _events = Channel.CreateUnbounded<ClientEvent>();
    private readonly Channel<Work> _work = Channel.CreateUnbounded<Work>();
    private readonly CancellationTokenSource _stop = new ();

    private Task _loop = Task.CompletedTask;
    private bool _isFinished;
    private int _isDisposed;

    public ClientSession(
        JoinTarget target, ClientIdentity identity, IConnectionProvider provider,
        TimeProvider time, ILogger<ClientSession> logger)
    {
        _target = target;
        _provider = provider;
        _time = time;
        _logger = logger;
        _protocol = new ClientProtocolState(identity, target.Token);
    }

    public ChannelReader<ClientEvent> Events => _events.Reader;

    public void Start() => _loop = Task.Run(() => RunAsync(_stop.Token));

    public void Send(IMessage message) => _work.Writer.TryWrite(new Outbound(message));

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 1)
            return;

        // Lets queued goodbyes, such as leaving the lobby, go out first.
        if (_protocol.IsWelcomed)
        {
            _work.Writer.TryWrite(new StopRequested());
            await Task.WhenAny(_loop, Task.Delay(StopTimeout));
        }

        await _stop.CancelAsync();
        await _loop;
        _stop.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await ConnectRepeatedlyAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("The client session stopped.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The client session failed.");
            Publish(new SessionFailed("The connection failed unexpectedly. Please try again."));
        }
    }

    private async Task ConnectRepeatedlyAsync(CancellationToken cancellationToken)
    {
        _machine.Connect();
        PublishState();
        TimeSpan? delay = TimeSpan.Zero;

        while (delay is { } wait)
        {
            await Task.Delay(wait, _time, cancellationToken);
            delay = await RunConnectionAsync(cancellationToken);
        }
    }

    private async Task<TimeSpan?> RunConnectionAsync(CancellationToken cancellationToken)
    {
        var error = "The connection to the host was lost.";
        try
        {
            await using var connection = await _provider.ConnectAsync(_target.Endpoint, cancellationToken);
            await ServeAsync(connection, cancellationToken);
        }
        catch (ConnectionException exception)
        {
            error = exception.Message;
        }

        return NextDelay(error);
    }

    private TimeSpan? NextDelay(string error)
    {
        if (_isFinished)
            return null;

        var isFirstAttempt = _machine.State == ConnectionState.Connecting;
        var delay = _machine.State == ConnectionState.Connected ? _machine.Lost() : _machine.AttemptFailed();
        PublishState();

        if (delay is null)
            Publish(new SessionFailed(DescribeFailure(isFirstAttempt, error)));

        return delay;
    }

    private string DescribeFailure(bool isFirstAttempt, string error)
    {
        if (!isFirstAttempt)
            return "Could not reconnect to the host.";

        return _target.IsInternet ? "Invite not found. Ask your friend to create a new one." : error;
    }

    private async Task ServeAsync(IConnection connection, CancellationToken cancellationToken)
    {
        await connection.SendAsync(_protocol.Greet(), cancellationToken);
        var pump = ProcessWorkAsync(connection, cancellationToken);
        try
        {
            await ProcessWorkAsync(connection, cancellationToken);
        }
        finally
        {
            _protocol.Disconnected();
            await connection.DisposeAsync();
            await pump;
        }
    }

    private async Task PumpAsync(IConnection connection, CancellationToken cancellationToken)
    {
        using var silence = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        silence.CancelAfter(SilenceLimit);
        try
        {
            await foreach (var frame in connection.ReceiveAllAsync(silence.Token))
            {
                silence.CancelAfter(SilenceLimit);
                _work.Writer.TryWrite(new Inbound(connection, frame));
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Stopped listening to the host.");
        }
        finally
        {
            _work.Writer.TryWrite(new Dropped(connection));
        }
    }

    // This loop alone touches the protocol state, which keeps frames in numbering order.
    private async Task ProcessWorkAsync(IConnection connection, CancellationToken cancellationToken)
    {
        await foreach (var work in _work.Reader.ReadAllAsync(cancellationToken))
        {
            switch (work)
            {
                case Outbound outbound:
                    await SendOrHoldAsync(connection, outbound.Message, cancellationToken);
                    break;
                case Inbound inbound when inbound.Connection == connection:
                    if (!await ReceiveAsync(connection, inbound.Frame, cancellationToken))
                        return;
                    break;
                case Dropped dropped when dropped.Connection == connection:
                    return;
                case StopRequested:
                    _isFinished = true;
                    return;
            }
        }
    }

    private async Task SendOrHoldAsync(
        IConnection connection, IMessage message, CancellationToken cancellationToken)
    {
        // Until welcomed, reliable messages only join the backlog, which preserves their order.
        var frame = _protocol.Write(message);
        if (_protocol.IsWelcomed)
            await connection.SendAsync(frame, cancellationToken);
    }

    /// <summary>False when this connection should be abandoned.</summary>
    private async Task<bool> ReceiveAsync(
        IConnection connection, string frame, CancellationToken cancellationToken)
    {
        var decoded = _protocol.Read(frame);
        if (!decoded.IsSuccess)
        {
            if (decoded.Error != DecodeError.Duplicate)
                _logger.LogWarning("Ignored a bad message from the host: {Error}.", decoded.Error);
            return true;
        }

        switch (decoded.Message)
        {
            case Welcome welcome:
                await AcceptAsync(connection, welcome, cancellationToken);
                break;
            case Ping ping:
                await AnswerAsync(connection, ping, cancellationToken);
                break;
            case Reject reject:
                HandleReject(reject);
                return false;
            default:
                Forward(decoded.Message);
                break;
        }

        return true;
    }

    private async Task AcceptAsync(IConnection connection, Welcome welcome, CancellationToken cancellationToken)
    {
        foreach (var frame in _protocol.Accept(welcome))
            await connection.SendAsync(frame, cancellationToken);

        _machine.Succeeded();
        Publish(new Welcomed(welcome.IsHost));
        PublishState();
    }

    private async Task AnswerAsync(IConnection connection, Ping ping, CancellationToken cancellationToken)
    {
        await connection.SendAsync(_protocol.Write(new Pong(ping.Id)), cancellationToken);

        if (ping.LastRoundTripMs is { } roundTrip)
            Publish(new RoundTripMeasured(roundTrip));
    }

    private void HandleReject(Reject reject)
    {
        if (reject.Reason == RejectReason.SessionExpired && _protocol.TryForgetSession())
            return;

        _isFinished = true;
        _machine.Close();
        Publish(new SessionFailed(RejectText.For(reject)));
    }

    private void Forward(IMessage message)
    {
        if (message is GameStart or Snapshot)
            _protocol.HasSeenGame = true;

        Publish(new MessageReceived(message));
    }

    private void PublishState() => Publish(new StateChanged(_machine.State, _machine.Attempt));

    private void Publish(ClientEvent clientEvent) => _events.Writer.TryWrite(clientEvent);

    private abstract record Work;

    private sealed record Outbound(IMessage Message) : Work;

    private sealed record Inbound(IConnection Connection, string Frame) : Work;

    private sealed record Dropped(IConnection Connection) : Work;

    private sealed record StopRequested : Work;
}
