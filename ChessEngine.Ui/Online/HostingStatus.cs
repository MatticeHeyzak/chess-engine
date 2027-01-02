namespace ChessEngine.Ui.Online;

/// <summary>How far the internet invite has progressed. The LAN address works in every stage.</summary>
public enum HostingStage
{
    Preparing,
    Downloading,
    Connecting,
    InviteReady,
    InternetUnavailable
}

/// <summary>An immutable picture of hosting, safe to read from the main thread.</summary>
public sealed record HostingStatus(HostingStage Stage, IReadOnlyList<string> LanAddresses)
{
    public int DownloadPercent { get; init; }
    public string? Invite { get; init; }
    public string? Error { get; init; }
}
