using ChessEngine.Ui.Appearance;
using Raylib_cs;

namespace ChessEngine.Ui.Widgets;

/// <summary>Formats and draws remaining time.</summary>
public static class ClockDisplay
{
    private const int FontSize = 24;
    private static readonly TimeSpan LowTime = TimeSpan.FromSeconds(10);

    public static string Format(TimeSpan time)
        => time < LowTime ? $"{time.TotalSeconds:0.0}" : $"{(int)time.TotalMinutes}:{time.Seconds:00}";

    public static void Draw(Rectangle area, TimeSpan remaining)
    {
        Raylib.DrawRectangleRounded(area, 0.25f, 8, remaining < LowTime ? Theme.Check : Theme.Button);
        Gui.TextCentered(Format(remaining), area, FontSize, Theme.Text);
    }
}
