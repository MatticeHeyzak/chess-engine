namespace ChessEngine.Game.Records;

/// <summary>Reserved shape for a future analysis feature; nothing produces it yet.</summary>
public sealed record AnalysisRecord(
    Guid GameId, string EngineId, AnalysisLimits Limits, IReadOnlyList<PlyAnalysis> Plies);

/// <summary>Search limits an analysis was run with.</summary>
public sealed record AnalysisLimits(int MaxDepth, int TimeMs);

/// <summary>The engine's opinion of one position.</summary>
public sealed record PlyAnalysis(int Ply, ulong Hash, string BestUci, int ScoreCp, int Depth);
