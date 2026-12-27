using System.Text.Json.Serialization;
using AlgoVision.Analysis.Contracts.Models;

namespace AlgoVision.Analysis.Contracts.Responses;

public class PolyMetricHealthResponse
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "ok";

    [JsonPropertyName("engine")]
    public string Engine { get; set; } = "PolyMetric";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0.0";

    [JsonPropertyName("supported_languages")]
    public List<string> SupportedLanguages { get; set; } = new();
}

public class CodeMetricsSummaryModel
{
    [JsonPropertyName("total_files")]
    public int TotalFiles { get; set; }

    [JsonPropertyName("total_lines")]
    public int TotalLines { get; set; }

    [JsonPropertyName("average_cyclomatic_complexity")]
    public double AverageCyclomaticComplexity { get; set; }

    [JsonPropertyName("max_cyclomatic_complexity")]
    public int MaxCyclomaticComplexity { get; set; }

    [JsonPropertyName("average_halstead_volume")]
    public double AverageHalsteadVolume { get; set; }

    [JsonPropertyName("hotspot_files")]
    public List<string> HotspotFiles { get; set; } = new();

    [JsonPropertyName("hotspot_functions")]
    public List<FunctionHotspotModel> HotspotFunctions { get; set; } = new();

    [JsonPropertyName("quality_score")]
    public double QualityScore { get; set; } = 100.0;
}

public class AnalysisResponse
{
    [JsonPropertyName("analysis_id")]
    public string AnalysisId { get; set; } = Guid.NewGuid().ToString("N");

    [JsonPropertyName("status")]
    public string Status { get; set; } = "completed";

    [JsonPropertyName("engine_version")]
    public string EngineVersion { get; set; } = "PolyMetric-1.0";

    [JsonPropertyName("used_remote_polymetric")]
    public bool UsedRemotePolyMetric { get; set; }

    [JsonPropertyName("language_inventory")]
    public List<LanguageInventoryItem> LanguageInventory { get; set; } = new();

    [JsonPropertyName("files")]
    public List<FileAstSummaryModel> Files { get; set; } = new();

    [JsonPropertyName("metrics")]
    public CodeMetricsSummaryModel Metrics { get; set; } = new();

    [JsonPropertyName("dependency_graph")]
    public DependencyGraphModel DependencyGraph { get; set; } = new();

    [JsonPropertyName("findings")]
    public List<FindingContract> Findings { get; set; } = new();

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = new();
}
