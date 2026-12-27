using AlgoVision.Core.Enums;

namespace AlgoVision.Core.DTOs;

public record UserDto(
    int Id,
    string Username,
    string Email,
    string? DisplayName,
    DateTime CreatedAt);

public record UserRegisterDto(
    string Username,
    string Email,
    string Password,
    string? DisplayName = null);

public record AlgorithmDto(
    int Id,
    int CategoryId,
    string CategoryName,
    string Name,
    string Description,
    string Pseudocode,
    string BestCase,
    string AverageCase,
    string WorstCase,
    string SpaceComplexity,
    AlgorithmType Type);

public record BenchmarkResultItemDto(
    string AlgorithmName,
    AlgorithmType AlgorithmType,
    int DataSize,
    DatasetDistribution Distribution,
    double ElapsedMilliseconds,
    long Comparisons,
    long Swaps,
    long Operations,
    long MemoryBytes,
    string TheoreticalComplexity,
    double TheoreticalOperations = 0)
{
    /// <summary>
    /// Measured / theoretical operations. Staying roughly constant as N grows means the
    /// measurement follows the theoretical growth; its absolute value is only a constant factor.
    /// </summary>
    public double OperationRatio => TheoreticalOperations > 0 ? Math.Round(Operations / TheoreticalOperations, 3) : 0;
}

public record ComparisonResultDto(
    IReadOnlyList<BenchmarkResultItemDto> Items,
    string FastestAlgorithm,
    string FewestComparisonsAlgorithm,
    string LowestMemoryAlgorithm,
    string Summary);

public class AIRequest
{
    public string Prompt { get; set; } = string.Empty;
    public string? AlgorithmName { get; set; }
    public string? Pseudocode { get; set; }
    public MetricsSnapshot? Metrics { get; set; }
    public AdvisorContextType ContextType { get; set; } = AdvisorContextType.General;
    public string? EvidenceContext { get; set; }
    public IReadOnlyList<(string Role, string Content)>? History { get; set; }
}

public class AIResponse
{
    public bool Success { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public bool IsFallback { get; set; }
    public string ProviderName { get; set; } = "OfflineFallback";
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    public static AIResponse CreateSuccess(string content, string providerName = "Gemini", bool isFallback = false) =>
        new() { Success = true, Content = content, ProviderName = providerName, IsFallback = isFallback };

    public static AIResponse CreateFailure(string error) =>
        new() { Success = false, ErrorMessage = error, ProviderName = "Error" };
}
