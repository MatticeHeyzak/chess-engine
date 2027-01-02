using ChessEngine.Game.Matches;
using ChessEngine.Game.Players;
using ChessEngine.Game.Records;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Play;

/// <summary>Creates games against the engine.</summary>
public sealed class BotGames(
    GameSession session, Table table, UserSettings settings, string defaultFen,
    ILoggerFactory loggers, TimeProvider time)
{
    private const string EngineName = "Engine";
    private const string EngineId = "chessengine-core";
    private static readonly TimeSpan ThinkTime = TimeSpan.FromSeconds(1);

    public void Start(SideChoice choice) => StartFrom(defaultFen, choice);

    public void StartFrom(string fen, SideChoice choice) => Begin(fen, choice.ToSeat());

    public void Restart()
    {
        if (table.Game is { } game)
            Begin(game.ToRecord().StartFen, game.LocalSeat);
    }

    private void Begin(string fen, Seat humanSeat)
    {
        var match = new GameMatch(CreateRecord(fen, humanSeat), time);
        var engine = new EngineController(
            humanSeat.Opposite(), ThinkTime, loggers.CreateLogger<EngineController>());

        table.Show(new LocalGame(match, humanSeat, engine));
        session.Show(Screen.Playing);
    }

    private GameRecord CreateRecord(string fen, Seat humanSeat)
    {
        var human = new PlayerInfo(settings.DisplayName, PlayerKind.Human, settings.PlayerId);
        var engine = new PlayerInfo(EngineName, PlayerKind.Engine, EngineId, EngineId);
        var (white, black) = humanSeat == Seat.White ? (human, engine) : (engine, human);

        return GameRecord.Create(fen, white, black, null, time.GetUtcNow());
    }
}
