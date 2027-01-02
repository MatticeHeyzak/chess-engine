using ChessEngine.Game.Records;
using ChessEngine.Ui.Appearance;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Widgets;
using Raylib_cs;

namespace ChessEngine.Ui.Renderer;

/// <summary>Where the host chooses colour, time and position.</summary>
public sealed class HostSetupRenderer(
    GameSession session, OnlineFlow online, HostSetup setup, TextField nameField) : IRenderer
{
    private const int FontSize = 18, PresetsPerRow = 4;
    private static readonly string[] SideLabels = ["White", "Black", "Random"];

    public void Draw()
    {
        if (session.Screen != Screen.HostLobby || online.IsCreating || online.Hosting is not null)
            return;

        var panel = Gui.ScreenPanel(560, 544, "Host a game");
        DrawSides(Gui.Row(panel, 68, 40));
        DrawPresets(panel);
        DrawCustom(Gui.Row(panel, 216, 36));
        DrawPosition(Gui.Row(panel, 268, 40));
        nameField.Draw(Gui.Row(panel, 320, 40));
        Gui.TextFitted(online.Error ?? "", Gui.Row(panel, 374, 28), FontSize, Theme.Check);

        if (Gui.Button(Gui.Row(panel, 416, 52), "Create game", primary: true))
            online.CreateGame(setup, nameField.Text);
        if (Gui.Button(Gui.Row(panel, 482, 44), "Back"))
            online.OpenMenu();
    }

    public void Load() { }
    public void Unload() { }

    private void DrawSides(Rectangle row)
    {
        for (var i = 0; i < SideLabels.Length; i++)
        {
            var side = (SideChoice)i;
            if (Gui.Button(Gui.Cell(row, i, SideLabels.Length), SideLabels[i], setup.Side == side, FontSize))
                setup.Side = side;
        }
    }

    private void DrawPresets(Rectangle panel)
    {
        var presets = TimeControlPreset.All;
        for (var i = 0; i < presets.Count; i++)
        {
            var isSelected = !setup.IsCustom && setup.PresetIndex == i;
            if (Gui.Button(PresetCell(panel, i), presets[i].Label, isSelected, FontSize))
                setup.UsePreset(i);
        }

        if (Gui.Button(PresetCell(panel, presets.Count), "Custom", setup.IsCustom, FontSize))
            setup.UseCustom();
    }

    private static Rectangle PresetCell(Rectangle panel, int index)
    {
        var row = Gui.Row(panel, 120 + index / PresetsPerRow * 48, 40);
        return Gui.Cell(row, index % PresetsPerRow, PresetsPerRow);
    }

    private void DrawCustom(Rectangle row)
    {
        if (!setup.IsCustom)
            return;

        DrawStepper(Gui.Cell(row, 0, 2), $"{setup.CustomMinutes} min", setup.ChangeMinutes);
        DrawStepper(Gui.Cell(row, 1, 2), $"+{setup.CustomIncrement} sec", setup.ChangeIncrement);
    }

    private static void DrawStepper(Rectangle area, string label, Action<int> change)
    {
        if (Gui.Button(area with { Width = area.Height }, "-"))
            change(-1);
        if (Gui.Button(area with { X = area.X + area.Width - area.Height, Width = area.Height }, "+"))
            change(1);

        Gui.TextCentered(label, area, FontSize, Theme.Text);
    }

    private void DrawPosition(Rectangle row)
    {
        var label = setup.CustomFen is null ? "Set up position" : "Edit custom position";
        if (Gui.Button(Gui.Cell(row, 0, 2), label, fontSize: FontSize))
            session.OpenEditor(forHost: true);

        if (Gui.Button(Gui.Cell(row, 1, 2), "Standard position", setup.CustomFen is null, FontSize))
            setup.CustomFen = null;
    }
}
