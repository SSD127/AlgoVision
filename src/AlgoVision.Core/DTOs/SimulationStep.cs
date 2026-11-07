using AlgoVision.Core.Enums;

namespace AlgoVision.Core.DTOs;

public class SimulationStep
{
    public int StepNumber { get; set; }
    public StepOperationType OperationType { get; set; }
    public int[] AffectedElements { get; set; } = Array.Empty<int>();
    public string StateData { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public MetricsSnapshot MetricsSnapshot { get; set; } = new(0, 0, 0, 0);

    public SimulationStep() { }

    public SimulationStep(
        int stepNumber,
        StepOperationType operationType,
        int[] affectedElements,
        string stateData,
        string description,
        MetricsSnapshot metricsSnapshot)
    {
        StepNumber = stepNumber;
        OperationType = operationType;
        AffectedElements = affectedElements;
        StateData = stateData;
        Description = description;
        MetricsSnapshot = metricsSnapshot;
    }
}
