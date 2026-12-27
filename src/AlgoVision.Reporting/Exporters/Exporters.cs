using System.Globalization;
using System.Net;
using System.Text;
using AlgoVision.Analysis.Contracts.Responses;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Interfaces;
using AlgoVision.Reporting.Templates;
using DevExpress.XtraReports.UI;

namespace AlgoVision.Reporting.Exporters;

public class PdfExporter : IReportExporter
{
    public string FileExtension => ".pdf";

    public byte[] ExportSimulationReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary)
    {
        var rows = steps.Select(s => (
            $"Adım {s.StepNumber}",
            s.OperationType.ToString(),
            string.Join(",", s.AffectedElements),
            s.Description));

        using var report = new AlgoVisionReportTemplate(
            $"AlgoVision Simülasyon Raporu — {algorithmName}",
            $"Toplam Adım: {steps.Count} | Karşılaştırma: {summary.Comparisons} | Yer Değiştirme: {summary.Swaps}",
            rows,
            ("Adım", "İşlem", "Etkilenen", "Açıklama"));

        using var ms = new MemoryStream();
        report.ExportToPdf(ms);
        return ms.ToArray();
    }

    public byte[] ExportBenchmarkReport(string title, IEnumerable<BenchmarkResultItemDto> items)
    {
        var rows = items.Select(i => (
            i.AlgorithmName,
            $"N={i.DataSize}",
            $"{i.ElapsedMilliseconds:F4} ms",
            $"Karşılaştırma: {i.Comparisons}, Yer Değ.: {i.Swaps}, Bellek: {i.MemoryBytes} B ({i.TheoreticalComplexity})"));

        using var report = new AlgoVisionReportTemplate(
            $"AlgoVision Benchmark Raporu — {title}",
            "Deneysel Performans ve Karmaşıklık Özeti",
            rows,
            ("Algoritma", "Boyut", "Süre", "Metrikler & Teorik Sınır"));

        using var ms = new MemoryStream();
        report.ExportToPdf(ms);
        return ms.ToArray();
    }

    public byte[] ExportRepositoryReport(string projectName, AnalysisResponse analysis)
    {
        var rows = analysis.Findings.Select(f => (
            $"{f.FindingId} [{f.Severity}]",
            f.Category,
            $"Güven: {f.Confidence}",
            $"{f.Title} — {f.Location.FilePath} (L{f.Location.StartLine ?? 0}) | {f.Recommendation}"));

        using var report = new AlgoVisionReportTemplate(
            $"AlgoVision Repository Intelligence — {projectName}",
            $"Motor: {analysis.EngineVersion} | Kalite Skoru: {analysis.Metrics.QualityScore}/100 | Dosya: {analysis.Metrics.TotalFiles}",
            rows,
            ("Bulgu / Önem", "Kategori", "Güven Düzeyi", "Konum & Öneri"));

        using var ms = new MemoryStream();
        report.ExportToPdf(ms);
        return ms.ToArray();
    }

    public XtraReport CreateSimulationXtraReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary) =>
        new AlgoVisionReportTemplate(
            $"AlgoVision Simülasyon Raporu — {algorithmName}",
            $"Adım: {steps.Count} | Karşılaştırma: {summary.Comparisons} | Yer Değiştirme: {summary.Swaps}",
            steps.Select(s => ($"Adım {s.StepNumber}", s.OperationType.ToString(), string.Join(",", s.AffectedElements), s.Description)),
            ("Adım", "İşlem", "Etkilenen", "Açıklama"));
}

public class ExcelExporter : IReportExporter
{
    public string FileExtension => ".csv";

    public byte[] ExportSimulationReport(string algorithmName, IReadOnlyList<SimulationStep> steps, MetricsSnapshot summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"\"AlgoVision Simulasyon Raporu: {CsvSafe(algorithmName)}\"");
        sb.AppendLine($"Toplam Adim,{steps.Count},Karsilastirma,{summary.Comparisons},Yer Degistirme,{summary.Swaps}");
        sb.AppendLine("Adim No,Islem Turu,Etkilenen Elemanlar,Aciklama");
        foreach (var s in steps)
        {
            sb.AppendLine($"{s.StepNumber},{s.OperationType},\"{string.Join(";", s.AffectedElements)}\",\"{CsvSafe(s.Description)}\"");
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    public byte[] ExportBenchmarkReport(string title, IEnumerable<BenchmarkResultItemDto> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Algoritma,Boyut,Dagilim,Sure (ms),Karsilastirma,Yer Degistirme,Bellek (Byte),Teorik,Islem,Teorik Islem,Oran");
        foreach (var i in items)
        {
            sb.AppendLine($"\"{CsvSafe(i.AlgorithmName)}\",{i.DataSize},{i.Distribution},{i.ElapsedMilliseconds.ToString("F4", CultureInfo.InvariantCulture)},{i.Comparisons},{i.Swaps},{i.MemoryBytes},\"{CsvSafe(i.TheoreticalComplexity)}\",{i.Operations},{i.TheoreticalOperations.ToString(CultureInfo.InvariantCulture)},{i.OperationRatio.ToString(CultureInfo.InvariantCulture)}");
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    public byte[] ExportFindingsCsv(string projectName, AnalysisResponse analysis)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BulguId,Kategori,Onem,Guven,Baslik,Dosya,Satir,Kanit,Oneri,Tradeoff");
        foreach (var f in analysis.Findings)
        {
            sb.AppendLine($"\"{CsvSafe(f.FindingId)}\",\"{CsvSafe(f.Category)}\",\"{CsvSafe(f.Severity)}\",\"{CsvSafe(f.Confidence)}\",\"{CsvSafe(f.Title)}\",\"{CsvSafe(f.Location.FilePath)}\",{f.Location.StartLine ?? 0},\"{CsvSafe(f.Evidence)}\",\"{CsvSafe(f.Recommendation)}\",\"{CsvSafe(f.Tradeoffs)}\"");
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

public class HtmlExporter
{
    public byte[] ExportRepositoryAnalysisHtml(string projectName, AnalysisResponse analysis)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html lang='tr'><head><meta charset='utf-8'/>");
        sb.AppendLine($"<title>AlgoVision Analiz Raporu - {WebUtility.HtmlEncode(projectName)}</title>");
        sb.AppendLine("<style>body{font-family:Segoe UI,Arial,sans-serif;background:#181825;color:#e5e7eb;margin:28px;}h1,h2{color:#a78bfa;}table{border-collapse:collapse;width:100%;margin-top:12px;background:#1f2235;}th,td{border:1px solid #374151;padding:8px 10px;text-align:left;font-size:13px;}th{background:#2a2e47;}.badge{padding:2px 8px;border-radius:4px;font-weight:bold;}</style></head><body>");
        sb.AppendLine($"<h1>AlgoVision Repository Intelligence: {WebUtility.HtmlEncode(projectName)}</h1>");
        sb.AppendLine($"<p><strong>Motor:</strong> {WebUtility.HtmlEncode(analysis.EngineVersion)} | <strong>Kalite Skoru:</strong> {analysis.Metrics.QualityScore}/100 | <strong>Dosya:</strong> {analysis.Metrics.TotalFiles} | <strong>Satır:</strong> {analysis.Metrics.TotalLines}</p>");
        sb.AppendLine("<h2>Dil Envanteri ve Analiz Kapsamı</h2><table><tr><th>Dil</th><th>Dosya</th><th>Satır</th><th>AST</th><th>Metrik</th><th>Bağımlılık</th><th>Güvenlik</th></tr>");
        foreach (var l in analysis.LanguageInventory)
        {
            sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(l.Language)}</td><td>{l.FileCount}</td><td>{l.LineCount}</td><td>{l.AstSupported}</td><td>{l.MetricsSupported}</td><td>{l.DependencySupported}</td><td>{l.SecuritySupported}</td></tr>");
        }
        sb.AppendLine("</table><h2>Bulgular ve Kanıtlar</h2><table><tr><th>ID</th><th>Kategori</th><th>Önem / Güven</th><th>Konum</th><th>Kanıt & Öneri</th></tr>");
        foreach (var f in analysis.Findings)
        {
            sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(f.FindingId)}</td><td>{WebUtility.HtmlEncode(f.Category)}</td><td>{WebUtility.HtmlEncode(f.Severity)} / {WebUtility.HtmlEncode(f.Confidence)}</td><td>{WebUtility.HtmlEncode(f.Location.FilePath)}:{f.Location.StartLine ?? 0}</td><td><strong>{WebUtility.HtmlEncode(f.Title)}</strong><br/>Kanıt: {WebUtility.HtmlEncode(f.Evidence)}<br/>Öneri: {WebUtility.HtmlEncode(f.Recommendation)}</td></tr>");
        }
        sb.AppendLine("</table></body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public byte[] ExportIdeaArchitectureHtml(IdeaAnalysisResultDto idea)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html lang='tr'><head><meta charset='utf-8'/>");
        sb.AppendLine($"<title>AlgoVision Idea-to-Architecture - {WebUtility.HtmlEncode(idea.Title)}</title>");
        sb.AppendLine("<style>body{font-family:Segoe UI,Arial,sans-serif;background:#181825;color:#e5e7eb;margin:28px;}h1,h2,h3{color:#a78bfa;}pre{background:#11131f;padding:12px;border-radius:6px;overflow:auto;}</style></head><body>");
        sb.AppendLine($"<h1>{WebUtility.HtmlEncode(idea.Title)}</h1><p>{WebUtility.HtmlEncode(idea.ProblemStatement)}</p>");
        sb.AppendLine("<h2>Gereksinimler</h2><ul>");
        foreach (var r in idea.FunctionalRequirements.Concat(idea.NonFunctionalRequirements))
            sb.AppendLine($"<li>{WebUtility.HtmlEncode(r)}</li>");
        sb.AppendLine("</ul>");
        foreach (var opt in idea.Options)
        {
            sb.AppendLine($"<h2>{WebUtility.HtmlEncode(opt.OptionName)}</h2><p>{WebUtility.HtmlEncode(opt.Summary)}</p>");
            sb.AppendLine($"<p><strong>Desen Gerekçesi:</strong> {WebUtility.HtmlEncode(opt.PatternJustification)}</p>");
            sb.AppendLine($"<h3>UML Class</h3><pre>{WebUtility.HtmlEncode(opt.UmlClassMermaid)}</pre>");
        }
        sb.AppendLine("</body></html>");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}
