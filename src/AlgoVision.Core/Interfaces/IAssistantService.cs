using AlgoVision.Core.DTOs;

namespace AlgoVision.Core.Interfaces;

public interface IAssistantService
{
    bool IsConfigured { get; }
    Task<AIResponse> SendPromptAsync(AIRequest request, CancellationToken cancellationToken = default);
    Task<AIResponse> ExplainAlgorithmAsync(string algorithmName, string pseudocode, CancellationToken cancellationToken = default);
    Task<AIResponse> ExplainComplexityAsync(string algorithmName, string timeComplexity, string spaceComplexity, CancellationToken cancellationToken = default);
    Task<AIResponse> ExplainBenchmarkResultsAsync(string algorithmName, MetricsSnapshot metrics, CancellationToken cancellationToken = default);
    Task<AIResponse> GenerateQuizAsync(string algorithmName, CancellationToken cancellationToken = default);
}
