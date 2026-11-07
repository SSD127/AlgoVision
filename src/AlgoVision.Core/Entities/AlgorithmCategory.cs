namespace AlgoVision.Core.Entities;

public class AlgorithmCategory : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // Navigation
    public virtual ICollection<Algorithm> Algorithms { get; set; } = new List<Algorithm>();

    public AlgorithmCategory() { }

    public AlgorithmCategory(string name, string description)
    {
        Name = name;
        Description = description;
    }
}
