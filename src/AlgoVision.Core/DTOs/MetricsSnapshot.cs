namespace AlgoVision.Core.DTOs;

public record MetricsSnapshot(
    long Comparisons,
    long Swaps,
    long Operations,
    double ElapsedMilliseconds,
    long MemoryBytes = 0);
