namespace ChessEngine.Net.Protocol;

/// <summary>Values both ends must agree on.</summary>
public static class ProtocolLimits
{
    public const int Version = 1;
    public const string WebSocketPath = "/ws";

    /// <summary>Cap on what the host accepts from a client, which is untrusted.</summary>
    public const int MaxClientMessageBytes = 64 * 1024;

    /// <summary>Cap on what a client accepts; large enough for a snapshot of the longest game.</summary>
    public const int MaxHostMessageBytes = 512 * 1024;

    public const int MaxMessagesPerSecond = 30;
    public const int MaxNameLength = 24;
    public const int MaxIdLength = 64;
    public const int MaxPly = 2048;

    public const int DefaultLanPort = 47600;
    public const int DiscoveryPort = 47601;
}
