using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;

namespace AlgoVision.Application.Queries;

public record DashboardSummaryDto(
    int TotalAlgorithms,
    int SavedSimulationsCount,
    int SavedDatasetsCount,
    int AnalyzedProjectsCount,
    int IdeaSessionsCount,
    int ConversationsCount,
    string ActiveAIProvider,
    bool PolyMetricConnected);

public record RepositoryProjectOverviewDto(
    Project Project,
    RepositoryAnalysis? LatestAnalysis,
    IReadOnlyList<FindingDto> Findings);
