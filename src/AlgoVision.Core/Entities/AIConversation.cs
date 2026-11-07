namespace AlgoVision.Core.Entities;

public class AIConversation : BaseEntity
{
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;

    // Navigation
    public virtual User? User { get; set; }
    public virtual ICollection<AIConversationMessage> Messages { get; set; } = new List<AIConversationMessage>();

    public AIConversation() { }

    public AIConversation(int userId, string title)
    {
        UserId = userId;
        Title = title;
    }
}

public class AIConversationMessage : BaseEntity
{
    public int ConversationId { get; set; }
    public string Role { get; set; } = "user"; // "user", "assistant", "system"
    public string Content { get; set; } = string.Empty;

    // Navigation
    public virtual AIConversation? Conversation { get; set; }

    public AIConversationMessage() { }

    public AIConversationMessage(int conversationId, string role, string content)
    {
        ConversationId = conversationId;
        Role = role;
        Content = content;
    }
}
