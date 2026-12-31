using System.Text.Json.Serialization;
using ChessEngine.Net.Protocol.Messages;

namespace ChessEngine.Net.Protocol.Serialization;

/// <summary>Source-generated JSON metadata for everything sent over the network.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(Envelope))]
[JsonSerializable(typeof(Hello))]
[JsonSerializable(typeof(Welcome))]
[JsonSerializable(typeof(Reject))]
[JsonSerializable(typeof(LobbyUpdate))]
[JsonSerializable(typeof(LobbyReady))]
[JsonSerializable(typeof(GameStart))]
[JsonSerializable(typeof(MoveSubmit))]
[JsonSerializable(typeof(MoveApplied))]
[JsonSerializable(typeof(MoveRejected))]
[JsonSerializable(typeof(ClockSync))]
[JsonSerializable(typeof(GameEnded))]
[JsonSerializable(typeof(Offer))]
[JsonSerializable(typeof(Resign))]
[JsonSerializable(typeof(SnapshotRequest))]
[JsonSerializable(typeof(Snapshot))]
[JsonSerializable(typeof(Presence))]
[JsonSerializable(typeof(Ping))]
[JsonSerializable(typeof(Pong))]
[JsonSerializable(typeof(LanBeacon))]
public sealed partial class ProtocolJsonContext : JsonSerializerContext;
