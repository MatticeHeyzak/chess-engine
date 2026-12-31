namespace ChessEngine.Net.Protocol.Transport;

/// <summary>States of a client's connection.</summary>
public enum ConnectionState
{
    Idle,
    Connecting,
    Connected,
    Reconnecting,
    Failed,
    Closed
}

/// <summary>Decides when a client may connect, retry or give up. It performs no I/O, so it is easy to test.</summary>
public sealed class ConnectionStateMachine(ReconnectPolicy policy)
{
    public ConnectionState State { get; private set; } = ConnectionState.Idle;
    public int Attempt { get; private set; }

    public void Connect()
    {
        Require(ConnectionState.Idle);
        State = ConnectionState.Connecting;
    }

    public void Succeeded()
    {
        Require(ConnectionState.Connecting, ConnectionState.Reconnecting);
        State = ConnectionState.Connected;
        Attempt = 0;
    }

    /// <summary>How long to wait before the first retry.</summary>
    public TimeSpan Lost()
    {
        Require(ConnectionState.Connected);
        return BeginReconnecting();
    }

    /// <summary>The wait before the next retry, or null when there will be none.</summary>
    public TimeSpan? AttemptFailed()
    {
        Require(ConnectionState.Connecting, ConnectionState.Reconnecting);

        // A first connection is not retried: the invite is probably wrong.
        if (State == ConnectionState.Connecting || Attempt >= policy.MaxAttempts)
        {
            State = ConnectionState.Failed;
            return null;
        }

        return policy.DelayBefore(++Attempt);
    }

    public TimeSpan RetryManually()
    {
        Require(ConnectionState.Failed);
        return BeginReconnecting();
    }

    public void Close() => State = ConnectionState.Closed;

    private TimeSpan BeginReconnecting()
    {
        State = ConnectionState.Reconnecting;
        Attempt = 1;
        return policy.DelayBefore(Attempt);
    }

    private void Require(params ReadOnlySpan<ConnectionState> allowed)
    {
        if (!allowed.Contains(State))
            throw new InvalidOperationException($"That step is not allowed while the connection is {State}");
    }
}
