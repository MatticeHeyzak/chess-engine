using System.Text.Json.Serialization;
using ChessEngine.Game.Records;

namespace ChessEngine.Game.Storage;

/// <summary>Source-generated JSON metadata, so saving works without reflection.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    WriteIndented = true)]
[JsonSerializable(typeof(GameRecord))]
[JsonSerializable(typeof(AnalysisRecord))]
public sealed partial class GameJsonContext : JsonSerializerContext;
