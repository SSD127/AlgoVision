using System.Text.Json;
using AlgoVision.Analysis.Contracts.Models;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;

namespace AlgoVision.Business.Mappers;

public static class EntityMappers
{
    public static UserDto ToDto(User user) =>
        new(user.Id, user.Username, user.Email, user.DisplayName, user.CreatedAt);

    public static AlgorithmDto ToDto(Algorithm a, string categoryName) =>
        new(a.Id, a.CategoryId, categoryName, a.Name, a.Description, a.Pseudocode, a.BestCase, a.AverageCase, a.WorstCase, a.SpaceComplexity, a.Type);

    public static FindingDto ToDto(Finding f) => new()
    {
        Id = f.Id,
        FindingId = f.FindingKey,
        Category = f.Category,
        Title = f.Title,
        Description = f.Description,
        FilePath = f.FilePath,
        ClassName = f.ClassName,
        MethodName = f.MethodName,
        StartLine = f.StartLine,
        EndLine = f.EndLine,
        Evidence = f.Evidence,
        Severity = f.Severity,
        Confidence = f.Confidence,
        ConfidenceScore = f.ConfidenceScore,
        Recommendation = f.RecommendationText,
        Tradeoffs = f.Tradeoffs,
        RuleId = f.RuleId
    };

    public static Finding ToEntity(int analysisId, FindingContract c) => new()
    {
        AnalysisId = analysisId,
        FindingKey = c.FindingId,
        Category = Enum.TryParse<FindingCategory>(c.Category, true, out var cat) ? cat : FindingCategory.Maintainability,
        Title = c.Title,
        Description = c.Description,
        FilePath = c.Location.FilePath,
        ClassName = c.Location.ClassName,
        MethodName = c.Location.MethodName,
        StartLine = c.Location.StartLine,
        EndLine = c.Location.EndLine,
        Evidence = c.Evidence,
        Severity = Enum.TryParse<FindingSeverity>(c.Severity, true, out var sev) ? sev : FindingSeverity.Medium,
        Confidence = Enum.TryParse<ConfidenceLevel>(c.Confidence, true, out var conf) ? conf : ConfidenceLevel.Medium,
        ConfidenceScore = c.ConfidenceScore,
        RecommendationText = c.Recommendation,
        Tradeoffs = c.Tradeoffs,
        RuleId = c.RuleId
    };

    public static FindingContract ToContract(Finding f) => new()
    {
        FindingId = f.FindingKey,
        Category = f.Category.ToString(),
        Title = f.Title,
        Description = f.Description,
        Location = new FindingLocationModel
        {
            FilePath = f.FilePath,
            ClassName = f.ClassName,
            MethodName = f.MethodName,
            StartLine = f.StartLine,
            EndLine = f.EndLine
        },
        Evidence = f.Evidence,
        Severity = f.Severity.ToString(),
        Confidence = f.Confidence.ToString(),
        ConfidenceScore = f.ConfidenceScore,
        Recommendation = f.RecommendationText,
        Tradeoffs = f.Tradeoffs,
        RuleId = f.RuleId
    };

    public static FindingDto ContractToDto(FindingContract c, int id = 0) => new()
    {
        Id = id,
        FindingId = c.FindingId,
        Category = Enum.TryParse<FindingCategory>(c.Category, true, out var cat) ? cat : FindingCategory.Maintainability,
        Title = c.Title,
        Description = c.Description,
        FilePath = c.Location.FilePath,
        ClassName = c.Location.ClassName,
        MethodName = c.Location.MethodName,
        StartLine = c.Location.StartLine,
        EndLine = c.Location.EndLine,
        Evidence = c.Evidence,
        Severity = Enum.TryParse<FindingSeverity>(c.Severity, true, out var sev) ? sev : FindingSeverity.Medium,
        Confidence = Enum.TryParse<ConfidenceLevel>(c.Confidence, true, out var conf) ? conf : ConfidenceLevel.Medium,
        ConfidenceScore = c.ConfidenceScore,
        Recommendation = c.Recommendation,
        Tradeoffs = c.Tradeoffs,
        RuleId = c.RuleId
    };

    public static DesignOptionDto ToDto(DesignOption o) => new()
    {
        Id = o.Id,
        OptionName = o.OptionName,
        ArchitectureStyle = o.ArchitectureStyle,
        Summary = o.Summary,
        RecommendedAlgorithms = DeserializeList(o.RecommendedAlgorithmsJson),
        RecommendedDataStructures = DeserializeList(o.RecommendedDataStructuresJson),
        RecommendedPatterns = DeserializeList(o.RecommendedPatternsJson),
        PatternJustification = o.PatternJustification,
        ApiDrafts = DeserializeList(o.ApiDraftJson),
        DataModelSummary = o.DataModelSummary,
        Pros = DeserializeList(o.ProsJson),
        Cons = DeserializeList(o.ConsJson),
        Assumptions = DeserializeList(o.AssumptionsJson),
        Risks = DeserializeList(o.RisksJson),
        RoadmapSteps = DeserializeList(o.RoadmapJson),
        UmlClassMermaid = o.UmlClassMermaid,
        UmlSequenceMermaid = o.UmlSequenceMermaid,
        UmlComponentMermaid = o.UmlComponentMermaid,
        Confidence = o.ConfidenceLevel
    };

    private static List<string> DeserializeList(string json) =>
        string.IsNullOrWhiteSpace(json) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
}
