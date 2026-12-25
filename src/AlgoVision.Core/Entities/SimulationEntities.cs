using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Entities;

public class SavedDataset : BaseEntity
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
    public string DataType { get; set; } = "Array";
    public int ElementCount { get; set; }

    public virtual User? User { get; set; }
    public virtual ICollection<Simulation> Simulations { get; set; } = new List<Simulation>();

    public SavedDataset() { }

    public SavedDataset(int userId, string name, string data, string dataType, int elementCount)
    {
        UserId = userId;
        Name = name;
        Data = data;
        DataType = dataType;
        ElementCount = elementCount;
    }
}

public class Simulation : BaseEntity
{
    public int UserId { get; set; }
    public int AlgorithmId { get; set; }
    public int? DatasetId { get; set; }
    public SimulationStatus Status { get; set; } = SimulationStatus.Created;
    public string? Note { get; set; }

    public virtual User? User { get; set; }
    public virtual Algorithm? Algorithm { get; set; }
    public virtual SavedDataset? Dataset { get; set; }
    public virtual ICollection<SimulationStepEntity> Steps { get; set; } = new List<SimulationStepEntity>();
    public virtual PerformanceResult? PerformanceResult { get; set; }

    public Simulation() { }

    public Simulation(int userId, int algorithmId, int? datasetId = null, string? note = null)
    {
        UserId = userId;
        AlgorithmId = algorithmId;
        DatasetId = datasetId;
        Note = note;
        Status = SimulationStatus.Created;
    }
}

public class SimulationStepEntity : BaseEntity
{
    public int SimulationId { get; set; }
    public int StepNumber { get; set; }
    public StepOperationType Operation { get; set; }
    public string StateData { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AffectedIndices { get; set; } = string.Empty;
    public string MetricsJson { get; set; } = string.Empty;

    public virtual Simulation? Simulation { get; set; }
}

public class PerformanceResult : BaseEntity
{
    public int SimulationId { get; set; }
    public double ExecutionTimeMs { get; set; }
    public long Comparisons { get; set; }
    public long Swaps { get; set; }
    public long MemoryMetricBytes { get; set; }
    public int ElementCount { get; set; }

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
