using AlgoVision.Core.DTOs;

namespace AlgoVision.Reporting.Services;

public interface IReportExporter
{
    string FileExtension { get; }
    byte[] ExportBenchmarkReport(string algorithmName, IEnumerable<BenchmarkResultItemDto> items);
    byte[] ExportSimulationReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary);
}
