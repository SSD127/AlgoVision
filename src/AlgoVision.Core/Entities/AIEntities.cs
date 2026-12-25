using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Entities;

public class AIConversation : BaseEntity
{
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public AdvisorContextType ContextType { get; set; } = AdvisorContextType.General;
    public int? ContextRefId { get; set; }

    public virtual User? User { get; set; }
    public virtual ICollection<AIConversationMessage> Messages { get; set; } = new List<AIConversationMessage>();
}

public class AIConversationMessage : BaseEntity
{
    public int ConversationId { get; set; }
    public string Role { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
    public string? EvidenceRef { get; set; }

    public virtual AIConversation? Conversation { get; set; }
}
