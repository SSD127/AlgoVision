using AlgoVision.Application.Commands;
using AlgoVision.Business.Managers;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;
using AlgoVision.Engine.ArchitectureDesign;

namespace AlgoVision.Application.UseCases;

public class IdeaToArchitectureUseCase
{
    private readonly IdeaArchitectureGenerator _generator = new();
    private readonly IdeaSessionManager _manager;
    private readonly IAssistantService _aiService;

    public IdeaToArchitectureUseCase(IdeaSessionManager manager, IAssistantService aiService)
    {
        _manager = manager;
        _aiService = aiService;
    }

    public async Task<(IdeaAnalysisResultDto Result, string? AiReview)> ExecuteAsync(
        AnalyzeIdeaCommand command,
        bool includeAiReview = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.ProblemStatement))
            throw new ValidationException("Proje fikri açıklaması boş olamaz.");

        var generated = _generator.AnalyzeIdea(new IdeaAnalysisInputDto(
            command.Title,
            command.ProblemStatement,
            command.Clarifications,
            command.Constraints));

        var persisted = await _manager.SaveIdeaSessionAsync(command.UserId, generated);

        string? aiReview = null;
        if (includeAiReview)
        {
            var resp = await _aiService.AdviseOnIdeaAsync(persisted, cancellationToken: cancellationToken);
            if (resp.Success) aiReview = resp.Content;
        }

        return (persisted, aiReview);
    }

    public Task<IReadOnlyList<IdeaSession>> GetHistoryAsync(int userId) =>
        _manager.GetUserIdeaSessionsAsync(userId);

    public Task<IdeaAnalysisResultDto> OpenAsync(int userId, int sessionId) =>
        _manager.LoadIdeaSessionAsync(userId, sessionId);

    public Task DeleteAsync(int userId, int sessionId) =>
        _manager.DeleteIdeaSessionAsync(userId, sessionId);
}
