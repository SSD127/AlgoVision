using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Entities;

public class Simulation : BaseEntity
{
    public int UserId { get; set; }
    public int AlgorithmId { get; set; }
    public int? DatasetId { get; set; }
    public SimulationStatus Status { get; set; } = SimulationStatus.Created;
    public string? Note { get; set; }

    // Navigation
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
