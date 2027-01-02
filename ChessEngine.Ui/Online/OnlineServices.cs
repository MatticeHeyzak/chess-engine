using ChessEngine.Net.Protocol.Transport;
using ChessEngine.Ui.Tunnel;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Online;

/// <summary>The outside-world dependencies of online play, assembled in the composition root.</summary>
public sealed record OnlineServices(
    ILoggerFactory Loggers,
    TimeProvider Time,
    IConnectionProvider Connections,
    Func<ITunnelProcess> CreateTunnel);
