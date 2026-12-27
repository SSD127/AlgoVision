using AlgoVision.Core.Enums;

namespace AlgoVision.Core.DTOs;

public record MetricsSnapshot(
    long Comparisons,
    long Swaps,
    long Operations,
    double ElapsedMilliseconds,
    long MemoryBytes = 0);

public class SimulationStep
{
    public int StepNumber { get; set; }
    public StepOperationType OperationType { get; set; }
    public int[] AffectedElements { get; set; } = Array.Empty<int>();
    public string StateData { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public MetricsSnapshot MetricsSnapshot { get; set; } = new(0, 0, 0, 0);
    public string VisualMode { get; set; } = "Array";

    public SimulationStep() { }

    public SimulationStep(
        int stepNumber,
        StepOperationType operationType,
        int[] affectedElements,
        string stateData,
        string description,
        MetricsSnapshot metricsSnapshot,
        string visualMode = "Array")
    {
        StepNumber = stepNumber;
        OperationType = operationType;
        AffectedElements = affectedElements;
        StateData = stateData;
        Description = description;
        MetricsSnapshot = metricsSnapshot;
        VisualMode = visualMode;
    }
}

public record SearchInput(int[] Array, int Target);

public record TreeInput(int[] Values, string TraversalMode = "Insert", int? Target = null);

public record GraphEdgeDto(int Source, int Target, double Weight = 1.0);

public record GraphInput(
    IReadOnlyList<int> Nodes,
    IReadOnlyList<GraphEdgeDto> Edges,
    int StartNode,
    int? TargetNode = null,
    bool IsDirected = false);

public class TreeVisualStateDto
{
    public List<TreeVisualNodeDto> Nodes { get; set; } = new();
    public List<int> TraversalOrder { get; set; } = new();
    public int? ActiveValue { get; set; }
}

public record TreeVisualNodeDto(int Value, int? LeftValue, int? RightValue);

public class GraphVisualStateDto
{
    public List<int> Nodes { get; set; } = new();
    public List<GraphEdgeDto> Edges { get; set; } = new();
    public List<int> VisitedNodes { get; set; } = new();
    public List<int> FrontierNodes { get; set; } = new();
    public List<GraphEdgeDto> HighlightedEdges { get; set; } = new();
    public Dictionary<int, string> Distances { get; set; } = new();
    public bool IsDirected { get; set; }
}
