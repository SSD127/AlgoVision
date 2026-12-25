using System.Text.Json;
using AlgoVision.Analysis.Contracts.Responses;
using AlgoVision.Business.Mappers;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Business.Managers;

public class ProjectAnalysisManager
{
    private readonly IUnitOfWork _uow;

    public ProjectAnalysisManager(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<(Project Project, RepositoryAnalysis Analysis, List<FindingDto> Findings)> SaveAnalysisAsync(
        int userId,
        string projectName,
        AnalysisSourceType sourceType,
        string sourceLocation,
        AnalysisResponse response)
    {
        var primaryLang = response.LanguageInventory.FirstOrDefault()?.Language ?? "Mixed";
        var project = new Project
        {
            UserId = userId,
            Name = string.IsNullOrWhiteSpace(projectName) ? "Analiz Projesi" : projectName.Trim(),
            SourceType = sourceType,
            SourceLocation = sourceLocation,
            PrimaryLanguage = primaryLang,
            Description = $"{response.Metrics.TotalFiles} dosya, {response.Metrics.TotalLines} satır"
        };
        await _uow.Projects.AddAsync(project);
        await _uow.SaveChangesAsync();

        var analysis = new RepositoryAnalysis
        {
            ProjectId = project.Id,
            Status = response.UsedRemotePolyMetric ? AnalysisStatus.Completed : AnalysisStatus.Partial,
            TotalFiles = response.Metrics.TotalFiles,
            TotalLines = response.Metrics.TotalLines,
            SupportedLanguagesJson = JsonSerializer.Serialize(response.LanguageInventory),
            CapabilityMatrixJson = JsonSerializer.Serialize(response.LanguageInventory),
            MetricsSummaryJson = JsonSerializer.Serialize(response.Metrics),
            DependencyGraphJson = JsonSerializer.Serialize(response.DependencyGraph),
            QualityScore = response.Metrics.QualityScore,
            EngineVersion = response.EngineVersion,
            SummaryNotes = string.Join(" | ", response.Warnings),
            CompletedAt = DateTime.UtcNow
        };
        await _uow.RepositoryAnalyses.AddAsync(analysis);
        await _uow.SaveChangesAsync();

        var findingEntities = response.Findings.Select(f => EntityMappers.ToEntity(analysis.Id, f)).ToList();
        if (findingEntities.Count > 0)
        {
            await _uow.Findings.AddRangeAsync(findingEntities);
            await _uow.SaveChangesAsync();
        }

        var dtos = findingEntities.Select(EntityMappers.ToDto).ToList();
        return (project, analysis, dtos);
    }

    public async Task<IReadOnlyList<(Project Project, RepositoryAnalysis? LatestAnalysis)>> GetUserProjectsAsync(int userId)
    {
        var projects = (await _uow.Projects.FindAsync(p => p.UserId == userId))
            .OrderByDescending(p => p.CreatedAt)
            .ToList();
        var analyses = (await _uow.RepositoryAnalyses.GetAllAsync())
            .GroupBy(a => a.ProjectId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.CreatedAt).FirstOrDefault());

        return projects.Select(p => (p, analyses.GetValueOrDefault(p.Id))).ToList();
    }

    public async Task<IReadOnlyList<FindingDto>> GetFindingsForAnalysisAsync(int analysisId)
    {
        var findings = await _uow.Findings.FindAsync(f => f.AnalysisId == analysisId);
        return findings.Select(EntityMappers.ToDto).ToList();
    }
}

public class IdeaSessionManager
{
    private readonly IUnitOfWork _uow;

    public IdeaSessionManager(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<IdeaAnalysisResultDto> SaveIdeaSessionAsync(int userId, IdeaAnalysisResultDto result)
    {
        var session = new IdeaSession
        {
            UserId = userId,
            Title = result.Title,
            ProblemStatement = result.ProblemStatement,
            FunctionalRequirementsJson = JsonSerializer.Serialize(result.FunctionalRequirements),
            NonFunctionalRequirementsJson = JsonSerializer.Serialize(result.NonFunctionalRequirements),
            AmbiguitiesJson = JsonSerializer.Serialize(result.AmbiguitiesAndQuestions),
            Status = result.NeedsClarification ? "NeedsClarification" : "Analyzed"
        };
        await _uow.IdeaSessions.AddAsync(session);
        await _uow.SaveChangesAsync();

        result.IdeaSessionId = session.Id;

        foreach (var opt in result.Options)
        {
            var entity = new DesignOption
            {
                IdeaSessionId = session.Id,
                OptionName = opt.OptionName,
                ArchitectureStyle = opt.ArchitectureStyle,
                Summary = opt.Summary,
                RecommendedAlgorithmsJson = JsonSerializer.Serialize(opt.RecommendedAlgorithms),
                RecommendedDataStructuresJson = JsonSerializer.Serialize(opt.RecommendedDataStructures),
                RecommendedPatternsJson = JsonSerializer.Serialize(opt.RecommendedPatterns),
                PatternJustification = opt.PatternJustification,
                ApiDraftJson = JsonSerializer.Serialize(opt.ApiDrafts),
                DataModelSummary = opt.DataModelSummary,
                ProsJson = JsonSerializer.Serialize(opt.Pros),
                ConsJson = JsonSerializer.Serialize(opt.Cons),
                AssumptionsJson = JsonSerializer.Serialize(opt.Assumptions),
                RisksJson = JsonSerializer.Serialize(opt.Risks),
                RoadmapJson = JsonSerializer.Serialize(opt.RoadmapSteps),
                UmlClassMermaid = opt.UmlClassMermaid,
                UmlSequenceMermaid = opt.UmlSequenceMermaid,
                UmlComponentMermaid = opt.UmlComponentMermaid,
                ConfidenceLevel = opt.Confidence
            };
            await _uow.DesignOptions.AddAsync(entity);
            await _uow.SaveChangesAsync();
            opt.Id = entity.Id;
        }

        return result;
    }

    public async Task<IReadOnlyList<IdeaSession>> GetUserIdeaSessionsAsync(int userId) =>
        (await _uow.IdeaSessions.FindAsync(i => i.UserId == userId))
        .OrderByDescending(i => i.CreatedAt)
        .ToList();

    public async Task<IReadOnlyList<DesignOptionDto>> GetOptionsForSessionAsync(int sessionId)
    {
        var opts = await _uow.DesignOptions.FindAsync(o => o.IdeaSessionId == sessionId);
        return opts.Select(EntityMappers.ToDto).ToList();
    }
}
