using ChessEngine.Core.BoardState;
using ChessEngine.Game.Records;
using ChessEngine.Server;

namespace ChessEngine.Ui.Online;

/// <summary>The host's choices, kept while moving between the setup screen and the editor.</summary>
public sealed class HostSetup
{
    private const int MinMinutes = 1, MaxMinutes = 180, MaxIncrement = 60;
    private const int SecondsPerMinute = 60;

    public SideChoice Side { get; set; } = SideChoice.Random;
    public int PresetIndex { get; private set; }
    public bool IsCustom { get; private set; }
    public int CustomMinutes { get; private set; } = 5;
    public int CustomIncrement { get; private set; }
    public string? CustomFen { get; set; }

    public TimeControl? TimeControl => IsCustom
        ? new TimeControl(CustomMinutes * SecondsPerMinute, CustomIncrement)
        : TimeControlPreset.All[PresetIndex].Control;

    public void UsePreset(int index)
    {
        PresetIndex = index;
        IsCustom = false;
    }

    public void UseCustom() => IsCustom = true;

    public void ChangeMinutes(int step) => CustomMinutes = Math.Clamp(CustomMinutes + step, MinMinutes, MaxMinutes);

    public void ChangeIncrement(int step) => CustomIncrement = Math.Clamp(CustomIncrement + step, 0, MaxIncrement);

    public RoomSettings ToRoomSettings() => new()
    {
        StartFen = CustomFen ?? Fen.StartPosition,
        TimeControl = TimeControl,
        HostSeat = Side.ToSeat()
    };
}
