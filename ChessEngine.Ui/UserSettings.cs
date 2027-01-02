using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Messages;
using ChessEngine.Ui.Appearance;

namespace ChessEngine.Ui;

public sealed class UserSettings
{
    private const string FallbackName = "Player";
    private int _themeIndex;

    public ThemePalette CurrentTheme => ThemePalettes.All[_themeIndex];

    public bool RotateBoard { get; private set; } = true;

    public string DisplayName { get; } = DefaultName();

    public string PlayerId { get; } = Guid.NewGuid().ToString("N");

    public void CycleTheme(int step)
    {
        var count = ThemePalettes.All.Count;
        _themeIndex = ((_themeIndex + step) % count + count) % count;
        Theme.Current = CurrentTheme;
    }

    public void ToggleRotateBoard() => RotateBoard = !RotateBoard;

    private static string DefaultName()
    {
        var name = Environment.UserName;
        name = name[..Math.Min(name.Length, ProtocolLimits.MaxNameLength)];
        return Hello.IsValidName(name) ? name : FallbackName;
    }
}
