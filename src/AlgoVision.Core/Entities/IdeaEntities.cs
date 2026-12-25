using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Entities;

public class IdeaSession : BaseEntity
{
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ProblemStatement { get; set; } = string.Empty;
    public string FunctionalRequirementsJson { get; set; } = "[]";
    public string NonFunctionalRequirementsJson { get; set; } = "[]";
    public string AmbiguitiesJson { get; set; } = "[]";
    public string ClarificationsJson { get; set; } = "[]";
    public string Status { get; set; } = "Analyzed";
    public int? SelectedOptionId { get; set; }

    public virtual User? User { get; set; }
    public virtual ICollection<DesignOption> DesignOptions { get; set; } = new List<DesignOption>();
}

public class DesignOption : BaseEntity
{
    public int IdeaSessionId { get; set; }
    public string OptionName { get; set; } = string.Empty;
    public ArchitectureStyle ArchitectureStyle { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string RecommendedAlgorithmsJson { get; set; } = "[]";
    public string RecommendedDataStructuresJson { get; set; } = "[]";
    public string RecommendedPatternsJson { get; set; } = "[]";
    public string PatternJustification { get; set; } = string.Empty;
    public string ApiDraftJson { get; set; } = "[]";
    public string DataModelSummary { get; set; } = string.Empty;
    public string ProsJson { get; set; } = "[]";
    public string ConsJson { get; set; } = "[]";
    public string AssumptionsJson { get; set; } = "[]";
    public string RisksJson { get; set; } = "[]";
    public string RoadmapJson { get; set; } = "[]";
    public string UmlClassMermaid { get; set; } = string.Empty;
    public string UmlSequenceMermaid { get; set; } = string.Empty;
    public string UmlComponentMermaid { get; set; } = string.Empty;
    public ConfidenceLevel ConfidenceLevel { get; set; } = ConfidenceLevel.Medium;

    public virtual IdeaSession? IdeaSession { get; set; }
}
