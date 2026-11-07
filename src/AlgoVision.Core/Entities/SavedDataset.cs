namespace AlgoVision.Core.Entities;

public class SavedDataset : BaseEntity
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty; // e.g. JSON string of numbers or vertices
    public string DataType { get; set; } = "IntegerArray";
    public int ElementCount { get; set; }

    // Navigation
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
