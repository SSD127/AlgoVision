using System.Text;
using AlgoVision.Core.DTOs;
using AlgoVision.Reporting.Services;

namespace AlgoVision.Reporting.Exporters;

public class ExcelExporter : IReportExporter
{
    public string FileExtension => ".csv";

    public byte[] ExportBenchmarkReport(string algorithmName, IEnumerable<BenchmarkResultItemDto> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Algoritma,Veri Boyutu (N),Sure (ms),Karsilastirma,Yer Degistirme,Bellek (Byte)");

        foreach (var item in items)
        {
            sb.AppendLine($"\"{item.AlgorithmName}\",{item.DataSize},{item.ElapsedMilliseconds:F4},{item.Comparisons},{item.Swaps},{item.MemoryBytes}");
        }

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    public byte[] ExportSimulationReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"AlgoVision Simulasyon Raporu: {algorithmName}");
        sb.AppendLine($"Rapor Tarihi: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Toplam Adim: {steps.Count}, Sure (ms): {summary.ElapsedMilliseconds:F2}, Karsilastirma: {summary.Comparisons}, Yer Degistirme: {summary.Swaps}");
        sb.AppendLine();
        sb.AppendLine("Adim No,Islem Turu,Etkilenen Elemanlar,Aciklama");

        foreach (var step in steps)
        {
            var elements = string.Join(";", step.AffectedElements);
            sb.AppendLine($"{step.StepNumber},{step.OperationType},\"{elements}\",\"{step.Description.Replace("\"", "\"\"")}\"");
        }

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }
}
