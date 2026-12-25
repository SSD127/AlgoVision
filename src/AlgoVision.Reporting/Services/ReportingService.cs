using AlgoVision.Analysis.Contracts.Responses;
using AlgoVision.Core.DTOs;
using AlgoVision.Reporting.Exporters;
using DevExpress.XtraReports.UI;

namespace AlgoVision.Reporting.Services;

public class ReportingService
{
    private readonly PdfExporter _pdf = new();
    private readonly ExcelExporter _excel = new();
    private readonly HtmlExporter _html = new();

    public byte[] ExportSimulationPdf(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary) =>
        _pdf.ExportSimulationReport(algorithmName, steps, summary);

    public byte[] ExportSimulationCsv(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary) =>
        _excel.ExportSimulationReport(algorithmName, steps, summary);

    public byte[] ExportBenchmarkPdf(string title, IEnumerable<BenchmarkResultItemDto> items) =>
        _pdf.ExportBenchmarkReport(title, items);

    public byte[] ExportBenchmarkCsv(string title, IEnumerable<BenchmarkResultItemDto> items) =>
        _excel.ExportBenchmarkReport(title, items);

    public byte[] ExportRepositoryPdf(string projectName, AnalysisResponse analysis) =>
        _pdf.ExportRepositoryReport(projectName, analysis);

    public byte[] ExportRepositoryCsv(string projectName, AnalysisResponse analysis) =>
        _excel.ExportFindingsCsv(projectName, analysis);

    public byte[] ExportRepositoryHtml(string projectName, AnalysisResponse analysis) =>
        _html.ExportRepositoryAnalysisHtml(projectName, analysis);

    public byte[] ExportIdeaHtml(IdeaAnalysisResultDto idea) =>
        _html.ExportIdeaArchitectureHtml(idea);

    public XtraReport BuildSimulationXtraReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary) =>
        _pdf.CreateSimulationXtraReport(algorithmName, steps, summary);

    public string BuildDependencyMermaid(AnalysisResponse analysis)
    {
        var lines = new List<string> { "flowchart LR" };
        foreach (var edge in analysis.DependencyGraph.Edges)
        {
            lines.Add($"    {Sanitize(edge.Source)}[\"{edge.Source}\"] --> {Sanitize(edge.Target)}[\"{edge.Target}\"]");
        }
        if (lines.Count == 1)
        {
            foreach (var n in analysis.DependencyGraph.Nodes)
            {
                lines.Add($"    {Sanitize(n.Id)}[\"{n.Label} ({n.Layer})\"]");
            }
        }
        return string.Join(Environment.NewLine, lines);

        static string Sanitize(string s) => new(s.Where(char.IsLetterOrDigit).ToArray());
    }
}
