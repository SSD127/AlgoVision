namespace AlgoVision.Core.DTOs;

public class AIRequest
{
    public string Prompt { get; set; } = string.Empty;
    public string? SystemContext { get; set; }
    public string? AlgorithmName { get; set; }
    public string? Pseudocode { get; set; }
    public MetricsSnapshot? Metrics { get; set; }
    public List<ChatMessageDto> History { get; set; } = new();
}

public record ChatMessageDto(string Role, string Content);

public class AIResponse
{
    public bool Success { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public static AIResponse CreateSuccess(string content) => new()
    {
        Success = true,
        Content = content
    };

    public static AIResponse CreateFailure(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage,
        Content = "AI servisine şu anda erişilemiyor. Lütfen internet bağlantınızı ve API anahtarınızı kontrol edin."
    };
}
