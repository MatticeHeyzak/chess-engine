using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Net.Protocol.Serialization;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Online;

/// <summary>A game announced on the local network.</summary>
public sealed record LanHost(string Name, string Address);

/// <summary>Listens for announced games while the join screen is open.</summary>
public sealed class LanDiscovery(TimeProvider time, ILogger<LanDiscovery> logger) : IAsyncDisposable
{
    private const int MaxHosts = 16;
    private const int MaxBeaconBytes = 1024;
    private static readonly TimeSpan Expiry = TimeSpan.FromSeconds(3);

    private readonly ConcurrentDictionary<string, (LanHost Host, long SeenAt)> _seen = new();
    private readonly CancellationTokenSource _stop = new();
    private Task _loop = Task.CompletedTask;

    public IReadOnlyList<LanHost> Hosts
        => [.. _seen.Values
            .Where(entry => time.GetElapsedTime(entry.SeenAt) < Expiry)
            .Select(entry => entry.Host)
            .OrderBy(host => host.Address)];

    public void Start() => _loop = Task.Run(() => ListenAsync(_stop.Token));

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _loop;
        _stop.Dispose();
    }

    private async Task ListenAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var socket = OpenSocket();
            while (true)
                Remember(await socket.ReceiveAsync(cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogDebug("Stopped looking for LAN games.");
        }
        catch (SocketException exception)
        {
            logger.LogWarning("LAN discovery is unavailable: {Reason}", exception.Message);
        }
    }

    // Address reuse lets two copies on one PC both listen.
    private static UdpClient OpenSocket()
    {
        var socket = new UdpClient(AddressFamily.InterNetwork);
        socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        socket.Client.Bind(new IPEndPoint(IPAddress.Any, ProtocolLimits.DiscoveryPort));
        return socket;
    }

    private void Remember(UdpReceiveResult packet)
    {
        if (Parse(packet.Buffer) is not { } beacon)
            return;

        // The sender's address is used, never one claimed inside the packet.
        var address = $"{packet.RemoteEndPoint.Address}:{beacon.Port}";
        if (_seen.Count >= MaxHosts && !_seen.ContainsKey(address))
            return;

        _seen[address] = (new LanHost(beacon.HostName, address), time.GetTimestamp());
    }

    private LanBeacon? Parse(byte[] payload)
    {
        if (payload.Length > MaxBeaconBytes)
            return null;

        try
        {
            var beacon = JsonSerializer.Deserialize(payload, ProtocolJsonContext.Default.LanBeacon);
            return beacon is { ProtocolVersion: ProtocolLimits.Version, Port: > 0 and <= IPEndPoint.MaxPort }
                   && Hello.IsValidName(beacon.HostName)
                ? beacon
                : null;
        }
        catch (JsonException exception)
        {
            logger.LogDebug(exception, "Ignored an unreadable LAN announcement.");
            return null;
        }
    }
}
