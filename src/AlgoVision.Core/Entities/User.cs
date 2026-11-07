namespace AlgoVision.Core.Entities;

public class User : BaseEntity
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? DisplayName { get; set; }

    // Navigation properties
    public virtual ICollection<Simulation> Simulations { get; set; } = new List<Simulation>();
    public virtual ICollection<SavedDataset> SavedDatasets { get; set; } = new List<SavedDataset>();
    public virtual ICollection<AIConversation> AIConversations { get; set; } = new List<AIConversation>();

    public User() { }

    public User(string username, string email, string passwordHash, string? displayName = null)
    {
        Username = username;
        Email = email;
        PasswordHash = passwordHash;
        DisplayName = displayName ?? username;
    }
}
