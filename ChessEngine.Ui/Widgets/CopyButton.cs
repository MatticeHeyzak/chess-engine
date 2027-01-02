using Raylib_cs;

namespace ChessEngine.Ui.Widgets;

/// <summary>Copies text and briefly says that it did.</summary>
public sealed class CopyButton(string label)
{
    private const double FeedbackSeconds = 1.5;
    private const int FontSize = 18;

    private double _copiedUntil;

    public void Draw(Rectangle area, string text)
    {
        var caption = Raylib.GetTime() < _copiedUntil ? "Copied!" : label;
        if (!Gui.Button(area, caption, primary: true, fontSize: FontSize))
            return;

        Raylib.SetClipboardText(text);
        _copiedUntil = Raylib.GetTime() + FeedbackSeconds;
    }
}
