using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Entities;

public class AlgorithmCategory : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public virtual ICollection<Algorithm> Algorithms { get; set; } = new List<Algorithm>();

    public AlgorithmCategory() { }

    public AlgorithmCategory(string name, string description)
    {
        Name = name;
        Description = description;
    }
}

public class Algorithm : BaseEntity
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Pseudocode { get; set; } = string.Empty;
    public string BestCase { get; set; } = string.Empty;
    public string AverageCase { get; set; } = string.Empty;
    public string WorstCase { get; set; } = string.Empty;
    public string SpaceComplexity { get; set; } = string.Empty;
    public AlgorithmType Type { get; set; }

    public virtual AlgorithmCategory? Category { get; set; }
    public virtual ICollection<Simulation> Simulations { get; set; } = new List<Simulation>();

    public Algorithm() { }

    public Algorithm(
        int categoryId,
        string name,
        string description,
        string pseudocode,
        string bestCase,
        string averageCase,
        string worstCase,
        string spaceComplexity,
        AlgorithmType type)
    {
        CategoryId = categoryId;
        Name = name;
        Description = description;
        Pseudocode = pseudocode;
        BestCase = bestCase;
        AverageCase = averageCase;
        WorstCase = worstCase;
        SpaceComplexity = spaceComplexity;
        Type = type;
    }
}
