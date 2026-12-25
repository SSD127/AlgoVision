namespace AlgoVision.Core.Entities;

public class User : BaseEntity
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? DisplayName { get; set; }

    public virtual ICollection<Simulation> Simulations { get; set; } = new List<Simulation>();
    public virtual ICollection<SavedDataset> SavedDatasets { get; set; } = new List<SavedDataset>();
    public virtual ICollection<AIConversation> AIConversations { get; set; } = new List<AIConversation>();
    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
    public virtual ICollection<IdeaSession> IdeaSessions { get; set; } = new List<IdeaSession>();

    public User() { }

    public User(string username, string email, string passwordHash, string? displayName = null)
    {
        Username = username;
        Email = email;
        PasswordHash = passwordHash;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? username : displayName.Trim();
    }
}
