using Raylib_cs;

namespace ChessEngine.Ui.Widgets;

/// <summary>Needs a second click, so nobody resigns by accident.</summary>
public sealed class ConfirmButton(string label)
{
    private const double ConfirmSeconds = 3;
    private const int FontSize = 18;

    private double _armedUntil;

    public bool Draw(Rectangle area, bool enabled = true)
    {
        var isArmed = Raylib.GetTime() < _armedUntil;
        if (!Gui.Button(area, isArmed ? "Sure?" : label, isArmed, FontSize, enabled))
            return false;

        _armedUntil = isArmed ? 0 : Raylib.GetTime() + ConfirmSeconds;
        return isArmed;
    }
}
