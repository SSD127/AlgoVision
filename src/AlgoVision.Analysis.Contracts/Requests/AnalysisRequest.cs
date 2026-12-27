using System.Text.Json.Serialization;

namespace AlgoVision.Analysis.Contracts.Requests;

public class AnalysisRequest
{
    [JsonPropertyName("source_type")]
    public string SourceType { get; set; } = "local_directory";

    [JsonPropertyName("source_location")]
    public string SourceLocation { get; set; } = string.Empty;

    /// <summary>
    /// Source files already read and checked by AlgoVision. The service never reads the disk or the network itself.
    /// </summary>
    [JsonPropertyName("files")]
    public List<SourceFileModel> Files { get; set; } = new();
}

public record SourceFileModel(
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("content")] string Content);
