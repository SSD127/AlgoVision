using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Application.Commands;

public record AnalyzeIdeaCommand(int UserId, string Title, string ProblemStatement, string? Clarifications = null, string? Constraints = null);

public record AnalyzeRepositoryCommand(
    int UserId,
    string ProjectName,
    AnalysisSourceType SourceType,
    string SourceLocation,
    bool PersistResult = true);

public record AskAdvisorCommand(
    int UserId,
    int? ConversationId,
    string Prompt,
    AdvisorContextType ContextType = AdvisorContextType.General,
    string? AlgorithmName = null,
    string? Pseudocode = null,
    MetricsSnapshot? Metrics = null,
    FindingDto? Finding = null,
    IdeaAnalysisResultDto? Idea = null);
