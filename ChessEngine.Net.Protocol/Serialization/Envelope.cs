using System.Text.Json;

namespace ChessEngine.Net.Protocol.Serialization;

/// <summary>The outer frame of every message: version, type and delivery numbers.</summary>
public sealed record Envelope(int V, string Type, long Seq, long Ack, JsonElement Payload);
