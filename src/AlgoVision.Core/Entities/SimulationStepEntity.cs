using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Entities;

public class SimulationStepEntity : BaseEntity
{
    public int SimulationId { get; set; }
    public int StepNumber { get; set; }
    public StepOperationType Operation { get; set; }
    public string StateData { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? AffectedIndices { get; set; }

    // Navigation
    public virtual Simulation? Simulation { get; set; }

    public SimulationStepEntity() { }

    public SimulationStepEntity(
        int simulationId,
        int stepNumber,
        StepOperationType operation,
        string stateData,
        string description,
        string? affectedIndices = null)
    {
        SimulationId = simulationId;
        StepNumber = stepNumber;
        Operation = operation;
        StateData = stateData;
        Description = description;
        AffectedIndices = affectedIndices;
    }
}
