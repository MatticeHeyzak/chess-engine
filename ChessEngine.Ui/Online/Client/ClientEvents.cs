using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Transport;

namespace ChessEngine.Ui.Online.Client;

/// <summary>Who this client says it is.</summary>
public sealed record ClientIdentity(string DisplayName, string PlayerId, string? HostKey = null)
{
    public override string ToString() => DisplayName;
}

/// <summary>Something the network thread reports to the main thread.</summary>
public abstract record ClientEvent;

/// <summary>The host sent a game or lobby message.</summary>
public sealed record MessageReceived(IMessage Message) : ClientEvent;

/// <summary>The connection moved to another state.</summary>
public sealed record StateChanged(ConnectionState State, int Attempt) : ClientEvent;

/// <summary>The host accepted this client.</summary>
public sealed record Welcomed(bool IsHost) : ClientEvent;

/// <summary>A new delay measurement.</summary>
public sealed record RoundTripMeasured(int Milliseconds) : ClientEvent;

/// <summary>The session is over, with the reason in plain language.</summary>
public sealed record SessionFailed(string Message) : ClientEvent;
