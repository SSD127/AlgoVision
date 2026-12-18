using System.Text;
using System.Globalization;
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
            sb.AppendLine($"\"{CsvSafe(item.AlgorithmName)}\",{item.DataSize},{item.ElapsedMilliseconds.ToString("F4", CultureInfo.InvariantCulture)},{item.Comparisons},{item.Swaps},{item.MemoryBytes}");
        }

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    public byte[] ExportSimulationReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"\"AlgoVision Simulasyon Raporu: {CsvSafe(algorithmName)}\"");
        sb.AppendLine($"Rapor Tarihi: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Toplam Adim: {steps.Count}, Sure (ms): {summary.ElapsedMilliseconds.ToString("F2", CultureInfo.InvariantCulture)}, Karsilastirma: {summary.Comparisons}, Yer Degistirme: {summary.Swaps}");
        sb.AppendLine();
        sb.AppendLine("Adim No,Islem Turu,Etkilenen Elemanlar,Aciklama");

        foreach (var step in steps)
        {
            var elements = string.Join(";", step.AffectedElements);
            sb.AppendLine($"{step.StepNumber},{step.OperationType},\"{elements}\",\"{CsvSafe(step.Description)}\"");
        }

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string CsvSafe(string value)
    {
        var trimmed = value.TrimStart();
        var safe = trimmed.Length > 0 && "=+-@".Contains(trimmed[0]) ? "'" + value : value;
        return safe.Replace("\"", "\"\"");
    }
}
