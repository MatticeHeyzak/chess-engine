namespace ChessEngine.Game.Storage;

public sealed record AppPaths(string Root)
{
    private const string ApplicationFolder = "ChessEngine";

    public string Games => Path.Combine(Root, "games");
    public string Logs => Path.Combine(Root, "logs");
    public string Tools => Path.Combine(Root, "tools");

    public static AppPaths Default()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return new AppPaths(Path.Combine(local, ApplicationFolder));
    }
}
