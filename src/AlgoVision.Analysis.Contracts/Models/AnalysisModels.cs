using System.Text.Json.Serialization;

namespace AlgoVision.Analysis.Contracts.Models;

public class FindingLocationModel
{
    [JsonPropertyName("file_path")]
    public string FilePath { get; set; } = string.Empty;

    [JsonPropertyName("class_name")]
    public string? ClassName { get; set; }

    [JsonPropertyName("method_name")]
    public string? MethodName { get; set; }

    [JsonPropertyName("start_line")]
    public int? StartLine { get; set; }

    [JsonPropertyName("end_line")]
    public int? EndLine { get; set; }
}

/// <summary>
/// Section 8.3 unified Finding data contract shared between PolyMetric and AlgoVision.
/// </summary>
public class FindingContract
{
    [JsonPropertyName("finding_id")]
    public string FindingId { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = "Complexity";

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("location")]
    public FindingLocationModel Location { get; set; } = new();

    [JsonPropertyName("evidence")]
    public string Evidence { get; set; } = string.Empty;

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "Medium";

    [JsonPropertyName("confidence")]
    public string Confidence { get; set; } = "Medium";

    [JsonPropertyName("confidence_score")]
    public double ConfidenceScore { get; set; } = 0.7;

    [JsonPropertyName("recommendation")]
    public string Recommendation { get; set; } = string.Empty;

    [JsonPropertyName("tradeoffs")]
    public string Tradeoffs { get; set; } = string.Empty;

    [JsonPropertyName("rule_id")]
    public string RuleId { get; set; } = string.Empty;
}

public class LanguageInventoryItem
{
    [JsonPropertyName("language")]
    public string Language { get; set; } = string.Empty;

    [JsonPropertyName("file_count")]
    public int FileCount { get; set; }

    [JsonPropertyName("line_count")]
    public int LineCount { get; set; }

    [JsonPropertyName("ast_supported")]
    public bool AstSupported { get; set; }

    [JsonPropertyName("metrics_supported")]
    public bool MetricsSupported { get; set; }

    [JsonPropertyName("dependency_supported")]
    public bool DependencySupported { get; set; }

    [JsonPropertyName("security_supported")]
    public bool SecuritySupported { get; set; }
}

public class FileAstSummaryModel
{
    [JsonPropertyName("file_path")]
    public string FilePath { get; set; } = string.Empty;

    [JsonPropertyName("language")]
    public string Language { get; set; } = string.Empty;

    [JsonPropertyName("line_count")]
    public int LineCount { get; set; }

    [JsonPropertyName("classes")]
    public List<string> Classes { get; set; } = new();

    [JsonPropertyName("methods")]
    public List<MethodMetricModel> Methods { get; set; } = new();

    [JsonPropertyName("imports")]
    public List<string> Imports { get; set; } = new();

    [JsonPropertyName("cyclomatic_complexity")]
    public int CyclomaticComplexity { get; set; }

    [JsonPropertyName("halstead_volume")]
    public double HalsteadVolume { get; set; }

    [JsonPropertyName("hotspot_score")]
    public double HotspotScore { get; set; }
}

public class MethodMetricModel
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("class_name")]
    public string? ClassName { get; set; }

    [JsonPropertyName("start_line")]
    public int StartLine { get; set; }

    [JsonPropertyName("end_line")]
    public int EndLine { get; set; }

    [JsonPropertyName("cyclomatic_complexity")]
    public int CyclomaticComplexity { get; set; }

    [JsonPropertyName("line_count")]
    public int LineCount { get; set; }

    [JsonPropertyName("nesting_depth")]
    public int NestingDepth { get; set; }

    [JsonPropertyName("parameter_count")]
    public int ParameterCount { get; set; }

    [JsonPropertyName("halstead_volume")]
    public double HalsteadVolume { get; set; }

    /// <summary>low, moderate, high or critical; empty when the engine does not rate functions.</summary>
    [JsonPropertyName("risk_level")]
    public string RiskLevel { get; set; } = string.Empty;
}

/// <summary>One row of the "riskiest functions" list; stored with the metrics so history can show it.</summary>
public class FunctionHotspotModel
{
    [JsonPropertyName("function")]
    public string Function { get; set; } = string.Empty;

    [JsonPropertyName("file_path")]
    public string FilePath { get; set; } = string.Empty;

    [JsonPropertyName("start_line")]
    public int StartLine { get; set; }

    [JsonPropertyName("line_count")]
    public int LineCount { get; set; }

    [JsonPropertyName("cyclomatic_complexity")]
    public int CyclomaticComplexity { get; set; }

    [JsonPropertyName("nesting_depth")]
    public int NestingDepth { get; set; }

    [JsonPropertyName("parameter_count")]
    public int ParameterCount { get; set; }

    [JsonPropertyName("halstead_volume")]
    public double HalsteadVolume { get; set; }

    [JsonPropertyName("risk_level")]
    public string RiskLevel { get; set; } = "low";
}

public class DependencyGraphModel
{
    [JsonPropertyName("nodes")]
    public List<DependencyNodeModel> Nodes { get; set; } = new();

    [JsonPropertyName("edges")]
    public List<DependencyEdgeModel> Edges { get; set; } = new();

    [JsonPropertyName("cycles")]
    public List<List<string>> Cycles { get; set; } = new();
}

public class DependencyNodeModel
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("layer")]
    public string Layer { get; set; } = "Unknown";

    [JsonPropertyName("coupling_in")]
    public int CouplingIn { get; set; }

    [JsonPropertyName("coupling_out")]
    public int CouplingOut { get; set; }
}

public class DependencyEdgeModel
{
    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("target")]
    public string Target { get; set; } = string.Empty;

    [JsonPropertyName("relation_type")]
    public string RelationType { get; set; } = "imports";
}
