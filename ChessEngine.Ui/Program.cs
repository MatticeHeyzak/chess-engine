using ChessEngine.Core.BoardState;
using ChessEngine.Game.Logging;
using ChessEngine.Game.Storage;
using ChessEngine.Net.Protocol;
using ChessEngine.Net.Protocol.Transport;
using ChessEngine.Ui;
using ChessEngine.Ui.Online;
using ChessEngine.Ui.Play;
using ChessEngine.Ui.Renderer;
using ChessEngine.Ui.Tunnel;
using ChessEngine.Ui.Updates;
using ChessEngine.Ui.Widgets;
using Microsoft.Extensions.Logging;

const int maxInviteLength = 200;

// Nothing may be awaited before Run returns: Raylib must stay on this thread.
var fen = args.Length > 0 ? args[0] : Fen.StartPosition;
var time = TimeProvider.System;
var paths = AppPaths.Default();

var logFile = new RollingFileOptions(paths.Logs, "chess.log");
using var loggers = LoggerFactory.Create(
    logging => logging.AddProvider(new RollingFileLoggerProvider(logFile, time)));
using var http = new HttpClient();

var installer = new CloudflaredInstaller(http, paths, loggers.CreateLogger<CloudflaredInstaller>());
var services = new OnlineServices(
    loggers,
    time,
    new WebSocketConnectionProvider(loggers.CreateLogger<WebSocketConnectionProvider>()),
    () => new CloudflaredTunnel(installer, loggers.CreateLogger<CloudflaredTunnel>()));

var session = new GameSession();
var settings = new UserSettings();
var table = new Table();
var layout = new BoardLayout(originX: 24, originY: 24, squareSize: 100);
var interaction = new BoardInteraction(session, table, layout, settings);

var store = new JsonGameRecordStore(paths.Games, loggers.CreateLogger<JsonGameRecordStore>());
var archive = new GameArchive(store, loggers.CreateLogger<GameArchive>());
var bots = new BotGames(session, table, settings, fen, loggers, time);
var online = new OnlineFlow(session, table, settings, services);
var flow = new GameFlow(session, table, online, archive);

var editor = new PositionEditor();
var editorPanel = new EditorPanelLayout(layout);
var editorInteraction = new PositionEditorInteraction(session, editor, layout, editorPanel);

var hostSetup = new HostSetup();
var nameField = new TextField(ProtocolLimits.MaxNameLength, "Your name") { Text = settings.DisplayName };
var inviteField = new TextField(maxInviteLength, "Invite code or LAN address");

IRenderer[] renderers =
[
    new BoardRenderer(layout),
    new LastMoveRenderer(layout, session, table),
    new CheckRenderer(layout, session, table),
    new MoveHighlightRenderer(layout, interaction),
    new PieceRenderer(session, table, layout, interaction),
    new PromotionPickerRenderer(table, layout, interaction),
    new SidebarRenderer(session, table, flow, layout),
    new OnlineControlsRenderer(session, online, layout),
    new PositionEditorRenderer(session, editor, layout, editorPanel, editorInteraction, bots, hostSetup),
    new ReconnectingRenderer(session, online, flow),
    new GameOverRenderer(session, table, flow, bots, online, archive),
    new MenuRenderer(session, bots, online),
    new MultiplayerMenuRenderer(session, online),
    new HostSetupRenderer(session, online, hostSetup, nameField),
    new HostLobbyRenderer(session, online),
    new JoinLobbyRenderer(session, online, nameField, inviteField),
    new SettingsRenderer(session, settings)
];

new ChessApplication(renderers, [interaction, online, table, flow, editorInteraction], layout).Run();

table.Clear();
await online.DisposeAsync();
await archive.FlushAsync();
