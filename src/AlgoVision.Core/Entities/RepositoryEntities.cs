using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Entities;

public class Project : BaseEntity
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public AnalysisSourceType SourceType { get; set; }
    public string SourceLocation { get; set; } = string.Empty;
    public string PrimaryLanguage { get; set; } = string.Empty;
    public string? Description { get; set; }

    public virtual User? User { get; set; }
    public virtual ICollection<RepositoryAnalysis> Analyses { get; set; } = new List<RepositoryAnalysis>();
}

public class RepositoryAnalysis : BaseEntity
{
    public int ProjectId { get; set; }
    public AnalysisStatus Status { get; set; } = AnalysisStatus.Pending;
    public int TotalFiles { get; set; }
    public int TotalLines { get; set; }
    public string SupportedLanguagesJson { get; set; } = "[]";
    public string CapabilityMatrixJson { get; set; } = "[]";
    public string MetricsSummaryJson { get; set; } = "{}";
    public string DependencyGraphJson { get; set; } = "{}";
    public double QualityScore { get; set; }
    public string EngineVersion { get; set; } = "PolyMetric-Contract-1.0";
    public string? SummaryNotes { get; set; }
    public DateTime? CompletedAt { get; set; }

    public virtual Project? Project { get; set; }
    public virtual ICollection<Finding> Findings { get; set; } = new List<Finding>();
    public virtual ICollection<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
}

public class Finding : BaseEntity
{
    public int AnalysisId { get; set; }
    public string FindingKey { get; set; } = string.Empty;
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
    public string RecommendationText { get; set; } = string.Empty;
    public string Tradeoffs { get; set; } = string.Empty;
    public string RuleId { get; set; } = string.Empty;

    public virtual RepositoryAnalysis? Analysis { get; set; }
    public virtual ICollection<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
}

public class Recommendation : BaseEntity
{
    public int AnalysisId { get; set; }
    public int? FindingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Rationale { get; set; } = string.Empty;
    public string? SuggestedCode { get; set; }
    public string? RefactoringSteps { get; set; }
    public string? TestScenario { get; set; }
    public string? UmlMermaid { get; set; }
    public string? EvidenceCitation { get; set; }
    public bool IsAiGenerated { get; set; }

    public virtual RepositoryAnalysis? Analysis { get; set; }
    public virtual Finding? Finding { get; set; }
}
