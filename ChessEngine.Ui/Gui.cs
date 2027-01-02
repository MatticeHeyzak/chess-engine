using ChessEngine.Ui.Appearance;
using Raylib_cs;

namespace ChessEngine.Ui;

public static class Gui
{
    private const int WrappedLineSpacing = 2;
    private const int MinFittedSize = 10;
    private const int TitleSize = 32;
    private const int PanelPadding = 32;
    private const int CellGap = 8;

    private static bool _clickUsed;

    public static void BeginFrame() => _clickUsed = false;

    public static bool Toggle(Rectangle r, bool value)
    {
        Raylib.DrawRectangleRounded(r, 1f, 16, value ? Theme.Accent : Theme.Button);

        const float inset = 4;
        var diameter = r.Height - inset * 2;
        var knobX = value ? r.X + r.Width - inset - diameter / 2 : r.X + inset + diameter / 2;
        Raylib.DrawCircle((int)knobX, (int)(r.Y + r.Height / 2), diameter / 2, Theme.Text);

        return Clicked(r);
    }

    public static bool Clicked(Rectangle r)
    {
        if (_clickUsed || !Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), r)
                       || !Raylib.IsMouseButtonPressed(MouseButton.Left))
            return false;

        _clickUsed = true;
        return true;
    }

    public static void TextCentered(string text, Rectangle r, int size, Color color)
    {
        var w = Raylib.MeasureText(text, size);
        Raylib.DrawText(text, (int)(r.X + (r.Width - w) / 2), (int)(r.Y + (r.Height - size) / 2), size, color);
    }

    /// <summary>Centred text that shrinks until it fits the width.</summary>
    public static void TextFitted(string text, Rectangle r, int maxSize, Color color)
    {
        var size = maxSize;
        while (size > MinFittedSize && Raylib.MeasureText(text, size) > r.Width)
            size--;

        TextCentered(text, r, size, color);
    }

    public static bool Button(Rectangle r, string text, bool primary = false, int fontSize = 22, bool enabled = true)
    {
        var hover = enabled && Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), r);
        var color = primary ? (hover ? Theme.AccentHover : Theme.Accent)
            : (hover ? Theme.ButtonHover : Theme.Button);

        // A disabled button looks like a plain one, but with dim text.
        Raylib.DrawRectangleRounded(r, 0.25f, 10, enabled ? color : Theme.Button);
        TextCentered(text, r, fontSize, enabled ? Theme.Text : Theme.TextDim);
        return enabled && Clicked(r);
    }

    /// <summary>Fills the window and draws a titled panel in the middle of it.</summary>
    public static Rectangle ScreenPanel(float width, float height, string title)
    {
        Raylib.DrawRectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight(), Theme.Background);
        return Panel(width, height, title);
    }

    /// <summary>A titled panel in the middle of the window, over whatever is already drawn.</summary>
    public static Rectangle Panel(float width, float height, string title)
    {
        var panel = new Rectangle(
            (Raylib.GetScreenWidth() - width) / 2, (Raylib.GetScreenHeight() - height) / 2, width, height);

        Raylib.DrawRectangleRounded(panel, 0.05f, 12, Theme.Panel);
        TextCentered(title, Row(panel, 14, 40), TitleSize, Theme.Text);
        return panel;
    }

    public static Rectangle Row(Rectangle panel, float top, float height)
        => new(panel.X + PanelPadding, panel.Y + top, panel.Width - PanelPadding * 2, height);

    public static Rectangle Cell(Rectangle row, int index, int count)
    {
        var width = (row.Width - CellGap * (count - 1)) / count;
        return new Rectangle(row.X + index * (width + CellGap), row.Y, width, row.Height);
    }

    /// <summary>Draws text word-wrapped to the width of <paramref name="area"/>.</summary>
    public static void TextWrapped(string text, Rectangle area, int size, Color color)
    {
        var line = "";
        var y = area.Y;

        foreach (var word in text.Split(' '))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";

            if (line.Length > 0 && Raylib.MeasureText(candidate, size) > area.Width)
            {
                Raylib.DrawText(line, (int)area.X, (int)y, size, color);
                y += size + WrappedLineSpacing;
                line = word;
            }
            else
            {
                line = candidate;
            }
        }

        Raylib.DrawText(line, (int)area.X, (int)y, size, color);
    }
}
