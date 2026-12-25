using System.Text.Json.Serialization;

namespace AlgoVision.Analysis.Contracts.Requests;

public class AnalysisRequest
{
    [JsonPropertyName("source_type")]
    public string SourceType { get; set; } = "local_directory";

    [JsonPropertyName("source_location")]
    public string SourceLocation { get; set; } = string.Empty;

    [JsonPropertyName("max_file_size_bytes")]
    public long MaxFileSizeBytes { get; set; } = 1_048_576;

    [JsonPropertyName("max_total_files")]
    public int MaxTotalFiles { get; set; } = 500;

    [JsonPropertyName("include_ast")]
    public bool IncludeAst { get; set; } = true;

    [JsonPropertyName("include_metrics")]
    public bool IncludeMetrics { get; set; } = true;

    [JsonPropertyName("include_dependency_graph")]
    public bool IncludeDependencyGraph { get; set; } = true;

    [JsonPropertyName("include_security")]
    public bool IncludeSecurity { get; set; } = true;
}
