using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace ChessEngine.Net.Protocol.Invites;

/// <summary>
/// The string a host shares for internet play. The domain is fixed here,
/// so a code can never point the client at another host.
/// </summary>
public sealed partial class InviteCode
{
    public const string DomainSuffix = ".trycloudflare.com";

    private InviteCode(string subdomain, string token)
    {
        Subdomain = subdomain;
        Token = token;
    }

    public string Subdomain { get; }
    public string Token { get; }
    public Uri Endpoint => new($"wss://{Subdomain}{DomainSuffix}{ProtocolLimits.WebSocketPath}");

    public string ToShareText() => $"{Subdomain}.{Token}";

    public static bool TryCreate(string? subdomain, string? token, [NotNullWhen(true)] out InviteCode? invite)
    {
        var isValid = subdomain is not null && token is not null
                      && SubdomainPattern().IsMatch(subdomain) && TokenPattern().IsMatch(token);

        invite = isValid ? new InviteCode(subdomain!, token!) : null;
        return isValid;
    }

    /// <returns>The first label of a tunnel host name, or null for any other host.</returns>
    public static string? SubdomainOf(string host)
        => host.EndsWith(DomainSuffix, StringComparison.Ordinal) ? host[..^DomainSuffix.Length] : null;

    [GeneratedRegex(@"^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\z", RegexOptions.CultureInvariant)]
    private static partial Regex SubdomainPattern();

    [GeneratedRegex(@"^[a-z0-9]{8,32}\z", RegexOptions.CultureInvariant)]
    private static partial Regex TokenPattern();
}
