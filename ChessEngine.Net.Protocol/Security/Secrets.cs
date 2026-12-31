using System.Security.Cryptography;
using System.Text;

namespace ChessEngine.Net.Protocol.Security;

/// <summary>Creates and compares the random secrets that guard a game.</summary>
public static class Secrets
{
    // Look-alike characters (i, l, o, 0, 1) are left out.
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";
    private const int InviteTokenLength = 12;
    private const int SessionSecretLength = 32;

    public static string NewInviteToken() => RandomNumberGenerator.GetString(Alphabet, InviteTokenLength);
    public static string NewSessionSecret() => RandomNumberGenerator.GetString(Alphabet, SessionSecretLength);

    /// <summary>Compares in constant time, so response timing reveals nothing.</summary>
    public static bool Matches(string? candidate, string expected)
        => candidate is not null
           && CryptographicOperations.FixedTimeEquals(Hash(candidate), Hash(expected));

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
