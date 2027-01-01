using System.Globalization;
using ChessEngine.Game.Records;
using ChessEngine.Net.Protocol;

namespace ChessEngine.Server.Host;

/// <summary>The command line of the headless server.</summary>
internal static class HostArguments
{
    private const int SecondsPerMinute = 60;

    public const string Usage =
        "Options: --port 47600  --time untimed|3+2  --fen \"<fen>\"  --host-seat white|black  --on-absence abort|claim";

    /// <exception cref="FormatException">An option or value is not understood.</exception>
    public static ServerOptions Parse(string[] args)
    {
        var room = new RoomSettings { HasLocalHost = false, OnGraceExpired = AbsenceDecision.Abort };
        var port = ProtocolLimits.DefaultLanPort;

        for (var i = 0; i < args.Length; i += 2)
        {
            var value = i + 1 < args.Length ? args[i + 1] : throw new FormatException($"{args[i]} needs a value.");

            if (args[i] == "--port")
                port = int.Parse(value, CultureInfo.InvariantCulture);
            else
                room = Apply(room, args[i], value);
        }

        return new ServerOptions(room, Environment.MachineName) { LanPort = port };
    }

    private static RoomSettings Apply(RoomSettings room, string option, string value) => (option, value) switch
    {
        ("--time", _) => room with { TimeControl = ParseTime(value) },
        ("--fen", _) => room with { StartFen = value },
        ("--host-seat", "white") => room with { HostSeat = Seat.White },
        ("--host-seat", "black") => room with { HostSeat = Seat.Black },
        ("--on-absence", "abort") => room with { OnGraceExpired = AbsenceDecision.Abort },
        ("--on-absence", "claim") => room with { OnGraceExpired = AbsenceDecision.ClaimWin },
        _ => throw new FormatException($"Unknown option: {option} {value}")
    };

    private static TimeControl? ParseTime(string value)
    {
        if (value == "untimed")
            return null;

        var parts = value.Split('+');
        if (parts.Length != 2)
            throw new FormatException("Write the time as minutes+increment, for example 3+2.");

        var control = new TimeControl(
            int.Parse(parts[0], CultureInfo.InvariantCulture) * SecondsPerMinute,
            int.Parse(parts[1], CultureInfo.InvariantCulture));

        return control.IsValid ? control : throw new FormatException("That time control is out of range.");
    }
}
