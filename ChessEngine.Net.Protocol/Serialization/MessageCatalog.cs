using System.Collections.Frozen;
using System.Text.Json.Serialization.Metadata;

namespace ChessEngine.Net.Protocol.Serialization;

/// <summary>Teh single list linking wire names to payload types, without reflection.</summary>
internal static class MessageCatalog
{
    private static ProtocolJsonContext Json => ProtocolJsonContext.Default;

    private static readonly (string Name, JsonTypeInfo Info)[] Entries =
    [
        ("hello", Json.Hello),
        ("welcome", Json.Welcome),
        ("reject", Json.Reject),
        ("lobby.update", Json.LobbyUpdate),
        ("lobby.ready", Json.LobbyReady),
        ("game.start", Json.GameStart),
        ("move.submit", Json.MoveSubmit),
        ("move.applied", Json.MoveApplied),
        ("move.rejected", Json.MoveRejected),
        ("clock.sync", Json.ClockSync),
        ("game.ended", Json.GameEnded),
        ("offer", Json.Offer),
        ("resign", Json.Resign),
        ("snapshot.request", Json.SnapshotRequest),
        ("snapshot", Json.Snapshot),
        ("presence", Json.Presence),
        ("ping", Json.Ping),
        ("pong", Json.Pong)
    ];

    private static readonly FrozenDictionary<string, JsonTypeInfo> InfoByName =
        Entries.ToFrozenDictionary(entry => entry.Name, entry => entry.Info);

    private static readonly FrozenDictionary<Type, string> NameByType =
        Entries.ToFrozenDictionary(entry => entry.Info.Type, entry => entry.Name);

    public static string NameOf(Type messageType) => NameByType[messageType];

    public static JsonTypeInfo? InfoFor(string name) => InfoByName.GetValueOrDefault(name);
}
