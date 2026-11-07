namespace AlgoVision.Core.Entities;

public class PerformanceResult : BaseEntity
{
    public int SimulationId { get; set; }
    public double ExecutionTimeMs { get; set; }
    public long Comparisons { get; set; }
    public long Swaps { get; set; }
    public long MemoryMetricBytes { get; set; }
    public int ElementCount { get; set; }

    // Navigation
    public virtual Simulation? Simulation { get; set; }

    public PerformanceResult() { }

    public PerformanceResult(
        int simulationId,
        double executionTimeMs,
        long comparisons,
        long swaps,
        long memoryMetricBytes,
        int elementCount)
    {
        SimulationId = simulationId;
        ExecutionTimeMs = executionTimeMs;
        Comparisons = comparisons;
        Swaps = swaps;
        MemoryMetricBytes = memoryMetricBytes;
        ElementCount = elementCount;
    }
}
