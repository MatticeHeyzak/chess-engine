using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Serialization;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Server.Discovery;

/// <summary>Announces a waiting ame so players on the same network need not type an address.</summary>
internal sealed class LanBeaconBroadcaster(LanBeacon beacon, Func<bool> shouldAnnounce, ILogger logger)
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(beacon, ProtocolJsonContext.Default.LanBeacon);
        var everyone = new IPEndPoint(IPAddress.Broadcast, ProtocolLimits.DiscoveryPort);

        try
        {
            using var socket = new UdpClient { EnableBroadcast = true };
            using var timer = new PeriodicTimer(Interval);

            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                if (shouldAnnounce())
                    await socket.SendAsync(payload, everyone, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogDebug("Stopped announcing the game.");
        }
        catch (SocketException exception)
        {
            // Discovery is a convenience; typing the address still works.
            logger.LogWarning("LAN discovery is unavailable: {Reason}", exception.Message);
        }
    }
}
