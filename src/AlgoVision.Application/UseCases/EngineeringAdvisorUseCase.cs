using AlgoVision.Application.Commands;
using AlgoVision.Application.Queries;
using AlgoVision.Analysis.Contracts.Client;
using AlgoVision.Business.Managers;
using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Application.UseCases;

public class EngineeringAdvisorUseCase
{
    private readonly IAssistantService _aiService;
    private readonly ConversationService _conversationService;

    public EngineeringAdvisorUseCase(IAssistantService aiService, ConversationService conversationService)
    {
        _aiService = aiService;
        _conversationService = conversationService;
    }

    public async Task<(int ConversationId, AIResponse Response)> AskAsync(AskAdvisorCommand command, CancellationToken cancellationToken = default)
    {
        int convId;
        if (command.ConversationId.HasValue)
        {
            convId = command.ConversationId.Value;
        }
        else
        {
            var title = command.Finding?.Title
                        ?? command.Idea?.Title
                        ?? command.AlgorithmName
                        ?? "Teknik Danışman Oturumu";
            var conv = await _conversationService.StartConversationAsync(command.UserId, title, command.ContextType);
            convId = conv.Id;
        }

        await _conversationService.AddMessageAsync(convId, "user", command.Prompt);

        AIResponse response;
        if (command.ContextType == AdvisorContextType.RepositoryFinding && command.Finding != null)
        {
            response = await _aiService.ExplainFindingAsync(command.Finding, command.Prompt, cancellationToken);
        }
        else if (command.ContextType == AdvisorContextType.IdeaSession && command.Idea != null)
        {
            response = await _aiService.AdviseOnIdeaAsync(command.Idea, command.Prompt, cancellationToken);
        }
        else
        {
            var evidence = command.Finding != null
                ? $"Finding={command.Finding.FindingId} | Location={command.Finding.FormattedLocation} | Evidence={command.Finding.Evidence}"
                : null;
            response = await _aiService.SendPromptAsync(new AIRequest
            {
                Prompt = command.Prompt,
                AlgorithmName = command.AlgorithmName,
                Pseudocode = command.Pseudocode,
                Metrics = command.Metrics,
                ContextType = command.ContextType,
                EvidenceContext = evidence
            }, cancellationToken);
        }

        await _conversationService.AddMessageAsync(
            convId,
            "assistant",
            response.Content,
            command.Finding?.FormattedLocation);

        return (convId, response);
    }
}
