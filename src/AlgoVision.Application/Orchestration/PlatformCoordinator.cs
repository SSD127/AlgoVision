using AlgoVision.Analysis.Contracts.Client;
using AlgoVision.Application.Queries;
using AlgoVision.Business.Managers;
using AlgoVision.Business.Services;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Application.Orchestration;

public class PlatformCoordinator
{
    private readonly AlgorithmService _algorithmService;
    private readonly SimulationHistoryService _simulationHistoryService;
    private readonly DatasetService _datasetService;
    private readonly ProjectAnalysisManager _projectManager;
    private readonly IdeaSessionManager _ideaManager;
    private readonly ConversationService _conversationService;
    private readonly IAssistantService _aiService;
    private readonly IPolyMetricClient _polyMetricClient;

    public PlatformCoordinator(
        AlgorithmService algorithmService,
        SimulationHistoryService simulationHistoryService,
        DatasetService datasetService,
        ProjectAnalysisManager projectManager,
        IdeaSessionManager ideaManager,
        ConversationService conversationService,
        IAssistantService aiService,
        IPolyMetricClient polyMetricClient)
    {
        _algorithmService = algorithmService;
        _simulationHistoryService = simulationHistoryService;
        _datasetService = datasetService;
        _projectManager = projectManager;
        _ideaManager = ideaManager;
        _conversationService = conversationService;
        _aiService = aiService;
        _polyMetricClient = polyMetricClient;
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(int userId, CancellationToken cancellationToken = default)
    {
        var algos = await _algorithmService.GetAllAlgorithmsAsync();
        var sims = await _simulationHistoryService.GetUserSimulationsAsync(userId);
        var datasets = await _datasetService.GetUserDatasetsAsync(userId);
        var projects = await _projectManager.GetUserProjectsAsync(userId);
        var ideas = await _ideaManager.GetUserIdeaSessionsAsync(userId);
        var convs = await _conversationService.GetUserConversationsAsync(userId);
        var polyHealth = await _polyMetricClient.CheckHealthAsync(cancellationToken);

        return new DashboardSummaryDto(
            algos.Count,
            sims.Count,
            datasets.Count,
            projects.Count,
            ideas.Count,
            convs.Count,
            _aiService.ActiveProviderName,
            polyHealth != null);
    }
}
