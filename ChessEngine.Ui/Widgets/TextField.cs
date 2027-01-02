using ChessEngine.Ui.Appearance;
using Raylib_cs;

namespace ChessEngine.Ui.Widgets;

/// <summary>A single-line, immediate-mode text box.</summary>
public sealed class TextField(int maxLength, string placeholder)
{
    private const int FontSize = 20;
    private const float TextInset = 10;
    private const char FirstPrintable = ' ', LastPrintable = '~';

    private string _text = "";
    private bool _isFocused;

    public string Text
    {
        get => _text;
        set => _text = value[..Math.Min(value.Length, maxLength)];
    }

    public void Draw(Rectangle area)
    {
        if (Raylib.IsMouseButtonPressed(MouseButton.Left))
            _isFocused = Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), area);

        if (_isFocused)
            ReadKeyboard();

        Raylib.DrawRectangleRounded(area, 0.25f, 10, Theme.Button);
        if (_isFocused)
            Raylib.DrawRectangleRoundedLinesEx(area, 0.25f, 10, 2, Theme.Accent);

        DrawText(area);
    }

    private void ReadKeyboard()
    {
        for (var code = Raylib.GetCharPressed(); code > 0; code = Raylib.GetCharPressed())
        {
            if (code is >= FirstPrintable and <= LastPrintable)
                Text += (char)code;
        }

        var erase = Raylib.IsKeyPressed(KeyboardKey.Backspace) || Raylib.IsKeyPressedRepeat(KeyboardKey.Backspace);
        if (erase && _text.Length > 0)
            _text = _text[..^1];

        if (Raylib.IsKeyDown(KeyboardKey.LeftControl) && Raylib.IsKeyPressed(KeyboardKey.V))
            Text += (Raylib.GetClipboardText_() ?? "").Trim();
    }

    private void DrawText(Rectangle area)
    {
        var isEmpty = _text.Length == 0 && !_isFocused;
        var shown = isEmpty ? placeholder : _text;

        // Keeps the end of a long value visible.
        while (shown.Length > 0 && Raylib.MeasureText(shown, FontSize) > area.Width - TextInset * 2)
            shown = shown[1..];

        var y = (int)(area.Y + (area.Height - FontSize) / 2);
        Raylib.DrawText(shown, (int)(area.X + TextInset), y, FontSize, isEmpty ? Theme.TextDim : Theme.Text);
    }
}
