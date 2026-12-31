namespace ChessEngine.Net.Protocol.Messages;

/// <summary>Marks a payload that can travel in an envelope and lets it check its own content.</summary>
public interface IMessage
{
    bool IsValid() => true;
}

/// <summary>Marks a message that is only useful now, so it is never re-sent after a reconnect.</summary>
public interface ITransientMessage : IMessage;
