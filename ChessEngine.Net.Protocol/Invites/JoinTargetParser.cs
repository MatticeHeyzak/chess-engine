using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;

namespace ChessEngine.Net.Protocol.Invites;

/// <summary>Understands whatever a player pastes into the join field, and refuses everything else.</summary>
public static class JoinTargetParser
{
    private const int MaxInputLength = 200;
    private const string EmptyError = "Paste the invite code or the host's address.";
    private const string FormatError = "That is not an invite code. Copy it again and paste the whole thing.";

    public static bool TryParse(string input, [NotNullWhen(true)] out JoinTarget? target, out string error)
    {
        var text = input.Trim().ToLowerInvariant();

        target = text.Length is 0 or > MaxInputLength ? null
            : text.Contains("://") ? FromUrl(text)
            : FromLanAddress(text) ?? FromInviteCode(text);

        error = target is not null ? "" : text.Length == 0 ? EmptyError : FormatError;
        return target is not null;
    }

    private static JoinTarget? FromInviteCode(string text)
    {
        var parts = text.Split('.');
        return parts.Length == 2 ? FromParts(parts[0], parts[1]) : null;
    }

    private static JoinTarget? FromUrl(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var url) || url.Scheme is not ("https" or "wss"))
            return null;

        if (url.UserInfo.Length > 0 || !url.IsDefaultPort)
            return null;

        return FromParts(InviteCode.SubdomainOf(url.Host), url.Fragment.TrimStart('#'));
    }

    private static JoinTarget? FromParts(string? subdomain, string token)
        => InviteCode.TryCreate(subdomain, token, out var invite)
            ? new JoinTarget(invite.Endpoint, invite.Token)
            : null;

    private static JoinTarget? FromLanAddress(string text)
    {
        var parts = text.Split(':');
        if (parts.Length > 2 || !TryReadPort(parts, out var port))
            return null;

        // Four groups are required because IPAddress also accepts shorthand such as "1.2".
        if (parts[0].Split('.').Length != 4 || !IPAddress.TryParse(parts[0], out var address))
            return null;

        return IsPrivate(address)
            ? new JoinTarget(new Uri($"ws://{address}:{port}{ProtocolLimits.WebSocketPath}"), null)
            : null;
    }

    private static bool TryReadPort(string[] parts, out int port)
    {
        port = ProtocolLimits.DefaultLanPort;
        if (parts.Length == 1)
            return true;

        return int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out port)
               && port is > IPEndPoint.MinPort and <= IPEndPoint.MaxPort;
    }

    private static bool IsPrivate(IPAddress address) => address.GetAddressBytes() is
        [10, _, _, _]
        or [127, _, _, _]
        or [192, 168, _, _]
        or [169, 254, _, _]
        or [172, >= 16 and <= 31, _, _]
        or [100, >= 64 and <= 127, _, _];
}
