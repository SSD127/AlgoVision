using AlgoVision.Core.Enums;

namespace AlgoVision.Core.DTOs;

public record IdeaAnalysisInputDto(
    string Title,
    string ProblemStatement,
    string? Clarifications = null,
    string? Constraints = null);

public class DesignOptionDto
{
    public int Id { get; set; }
    public string OptionName { get; set; } = string.Empty;
    public ArchitectureStyle ArchitectureStyle { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<string> RecommendedAlgorithms { get; set; } = new();
    public List<string> RecommendedDataStructures { get; set; } = new();
    public List<string> RecommendedPatterns { get; set; } = new();
    public string PatternJustification { get; set; } = string.Empty;
    public List<string> ApiDrafts { get; set; } = new();
    public string DataModelSummary { get; set; } = string.Empty;
    public List<string> Pros { get; set; } = new();
    public List<string> Cons { get; set; } = new();
    public List<string> Assumptions { get; set; } = new();
    public List<string> Risks { get; set; } = new();
    public List<string> RoadmapSteps { get; set; } = new();
    public string UmlClassMermaid { get; set; } = string.Empty;
    public string UmlSequenceMermaid { get; set; } = string.Empty;
    public string UmlComponentMermaid { get; set; } = string.Empty;
    public ConfidenceLevel Confidence { get; set; }
}

public class IdeaAnalysisResultDto
{
    public int IdeaSessionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ProblemStatement { get; set; } = string.Empty;
    public List<string> FunctionalRequirements { get; set; } = new();
    public List<string> NonFunctionalRequirements { get; set; } = new();
    public List<string> AmbiguitiesAndQuestions { get; set; } = new();
    public bool NeedsClarification { get; set; }
    public List<DesignOptionDto> Options { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class FindingDto
{
    public int Id { get; set; }
    public string FindingId { get; set; } = string.Empty;
    public FindingCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? ClassName { get; set; }
    public string? MethodName { get; set; }
    public int? StartLine { get; set; }
    public int? EndLine { get; set; }
    public string Evidence { get; set; } = string.Empty;
    public FindingSeverity Severity { get; set; }
    public ConfidenceLevel Confidence { get; set; }
    public double ConfidenceScore { get; set; }
    public string Recommendation { get; set; } = string.Empty;
    public string Tradeoffs { get; set; } = string.Empty;
    public string RuleId { get; set; } = string.Empty;

    public string FormattedLocation =>
        string.IsNullOrWhiteSpace(ClassName) && string.IsNullOrWhiteSpace(MethodName) && StartLine is null
            ? FilePath
            : $"{FilePath}" +
              (string.IsNullOrWhiteSpace(ClassName) ? "" : $" :: {ClassName}") +
              (string.IsNullOrWhiteSpace(MethodName) ? "" : $".{MethodName}()") +
              (StartLine.HasValue ? $" (L{StartLine}" + (EndLine.HasValue && EndLine != StartLine ? $"-{EndLine}" : "") + ")" : "");
}

public class EngineeringAdviceDto
{
    public string Summary { get; set; } = string.Empty;
    public string? SampleCode { get; set; }
    public string? RefactoringOptions { get; set; }
    public string? TestScenario { get; set; }
    public string? UmlMermaid { get; set; }
    public string? EvidenceCitation { get; set; }
    public bool IsFallback { get; set; }
    public string ProviderName { get; set; } = "OfflineFallback";
}
