namespace ChessEngine.Net.Protocol.Invites;

/// <summary>Where to connect, and the secret to present if the game needs one.</summary>
public sealed record JoinTarget(Uri Endpoint, string? Token)
{
    public bool IsInternet => Token is not null;

    // Keeps the token out of logs
    public override string ToString() => Endpoint.ToString();
}
