using System.Text;
using AlgoVision.Core.DTOs;
using AlgoVision.Reporting.Services;

namespace AlgoVision.Reporting.Exporters;

public class PdfExporter : IReportExporter
{
    public string FileExtension => ".txt";

    public byte[] ExportBenchmarkReport(string algorithmName, IEnumerable<BenchmarkResultItemDto> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("==========================================================================");
        sb.AppendLine($"         ALGOVISION BENCHMARK VE PERFORMANS RAPORU: {algorithmName.ToUpperInvariant()}");
        sb.AppendLine("==========================================================================");
        sb.AppendLine($"Tarih: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("--------------------------------------------------------------------------");
        sb.AppendLine(string.Format("{0,-20} | {1,-10} | {2,-12} | {3,-14} | {4,-14}", "Algoritma", "Boyut (N)", "Sure (ms)", "Karsilastirma", "Yer Degistirme"));
        sb.AppendLine("--------------------------------------------------------------------------");

        foreach (var item in items)
        {
            sb.AppendLine(string.Format("{0,-20} | {1,-10} | {2,-12:F4} | {3,-14} | {4,-14}",
                item.AlgorithmName, item.DataSize, item.ElapsedMilliseconds, item.Comparisons, item.Swaps));
        }

        sb.AppendLine("==========================================================================");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public byte[] ExportSimulationReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("==========================================================================");
        sb.AppendLine($"         ALGOVISION SIMULASYON ANALIZ RAPORU: {algorithmName.ToUpperInvariant()}");
        sb.AppendLine("==========================================================================");
        sb.AppendLine($"Tarih: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Toplam Adim Sayisi: {steps.Count}");
        sb.AppendLine($"Toplam Karsilastirma: {summary.Comparisons}");
        sb.AppendLine($"Toplam Yer Degistirme / Tasima: {summary.Swaps}");
        sb.AppendLine("--------------------------------------------------------------------------");
        sb.AppendLine("ADIM DETAYLARI:");
        sb.AppendLine("--------------------------------------------------------------------------");

        foreach (var step in steps)
        {
            sb.AppendLine($"[Adım {step.StepNumber:D3}] [{step.OperationType,-12}] {step.Description}");
        }

        sb.AppendLine("==========================================================================");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
