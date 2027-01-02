using ChessEngine.Net.Protocol.Transport;

namespace ChessEngine.Test;

public class ConnectionStateMachineTests
{
    [Fact]
    public void FirstConnectionIsNotRetried()
    {
        var machine = new ConnectionStateMachine(new ReconnectPolicy());
        machine.Connect();

        var delay = machine.AttemptFailed();

        Assert.Null(delay);
        Assert.Equal(ConnectionState.Failed, machine.State);
    }

    [Fact]
    public void RetryDelaysDoubleUpToTheMaximum()
    {
        var machine = Connected(new ReconnectPolicy());

        List<double> delays = [machine.Lost().TotalSeconds];
        for (var i = 0; i < 5; i++)
            delays.Add(machine.AttemptFailed()!.Value.TotalSeconds);

        Assert.Equal([0.5, 1, 2, 4, 8, 8], delays);
    }

    [Fact]
    public void GivesUpAfterTheLastAttempt()
    {
        var machine = Connected(new ReconnectPolicy { MaxAttempts = 2 });
        machine.Lost();

        Assert.NotNull(machine.AttemptFailed());
        Assert.Null(machine.AttemptFailed());
        Assert.Equal(ConnectionState.Failed, machine.State);
    }

    [Fact]
    public void SuccessResetsTheAttemptCount()
    {
        var machine = Connected(new ReconnectPolicy());
        machine.Lost();

        machine.Succeeded();

        Assert.Equal(0, machine.Attempt);
        Assert.Equal(ConnectionState.Connected, machine.State);
    }

    [Fact]
    public void IllegalTransitionThrows()
    {
        var machine = new ConnectionStateMachine(new ReconnectPolicy());

        Assert.Throws<InvalidOperationException>(() => machine.Lost());
    }

    private static ConnectionStateMachine Connected(ReconnectPolicy policy)
    {
        var machine = new ConnectionStateMachine(policy);
        machine.Connect();
        machine.Succeeded();
        return machine;
    }
}
