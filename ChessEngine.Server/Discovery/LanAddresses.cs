using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace ChessEngine.Server.Discovery;

/// <summary>Finds the addresses a friend on the same network can type.</summary>
public static class LanAddresses
{
    /// <summary>Adapter with a gateway come first, which skips most virtual adapters.</summary>
    public static IReadOnlyList<IPAddress> Find()
        => [.. NetworkInterface.GetAllNetworkInterfaces()
            .Where(IsUsable)
            .Select(adapter => adapter.GetIPProperties())
            .OrderByDescending(properties => properties.GatewayAddresses.Count > 0)
            .SelectMany(properties => properties.UnicastAddresses)
            .Select(unicast => unicast.Address)
            .Where(address => address.AddressFamily == AddressFamily.InterNetwork)];

    private static bool IsUsable(NetworkInterface adapter)
        => adapter.OperationalStatus == OperationalStatus.Up
           && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback;
}
