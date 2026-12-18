using System.Globalization;
using System.Text;
using AlgoVision.Core.DTOs;
using AlgoVision.Reporting.Services;

namespace AlgoVision.Reporting.Exporters;

public class PdfExporter : IReportExporter
{
    public string FileExtension => ".pdf";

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
        return CreatePdf(sb.ToString());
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
        return CreatePdf(sb.ToString());
    }

    private static byte[] CreatePdf(string text)
    {
        var lines = text.Replace("\r", "").Split('\n').Select(ToPdfText).ToArray();
        var pages = lines.Chunk(48).ToArray();
        if (pages.Length == 0) pages = new[] { Array.Empty<string>() };

        var objects = new List<byte[]>();
        objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
        var kids = string.Join(" ", Enumerable.Range(0, pages.Length).Select(i => $"{4 + i * 2} 0 R"));
        objects.Add(Ascii($"<< /Type /Pages /Kids [{kids}] /Count {pages.Length} >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>"));

        for (var i = 0; i < pages.Length; i++)
        {
            var pageId = 4 + i * 2;
            var streamId = pageId + 1;
            var content = new StringBuilder("BT\n/F1 9 Tf\n40 800 Td\n12 TL\n");
            foreach (var line in pages[i])
                content.Append('(').Append(line.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)")).Append(") Tj\nT*\n");
            content.Append("ET");
            var stream = Ascii(content.ToString());
            objects.Add(Ascii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {streamId} 0 R >>"));
            objects.Add(Join(Ascii($"<< /Length {stream.Length} >>\nstream\n"), stream, Ascii("\nendstream")));
        }

        using var output = new MemoryStream();
        Write(output, Ascii("%PDF-1.4\n%AlgoVision\n"));
        var offsets = new List<long> { 0 };
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            Write(output, Ascii($"{i + 1} 0 obj\n"));
            Write(output, objects[i]);
            Write(output, Ascii("\nendobj\n"));
        }
        var xrefOffset = output.Position;
        Write(output, Ascii($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        foreach (var offset in offsets.Skip(1)) Write(output, Ascii($"{offset:0000000000} 00000 n \n"));
        Write(output, Ascii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF"));
        return output.ToArray();
    }

    private static string ToPdfText(string line)
    {
        var normalized = line.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder();
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            result.Append(c switch { 'ı' => 'i', 'İ' => 'I', 'ş' => 's', 'Ş' => 'S', 'ğ' => 'g', 'Ğ' => 'G', 'ç' => 'c', 'Ç' => 'C', 'ö' => 'o', 'Ö' => 'O', 'ü' => 'u', 'Ü' => 'U', _ => c });
        }
        return new string(result.ToString().Where(c => c is >= ' ' and <= '~').Take(110).ToArray());
    }

    private static byte[] Ascii(string value) => Encoding.ASCII.GetBytes(value);
    private static byte[] Join(params byte[][] chunks) => chunks.SelectMany(x => x).ToArray();
    private static void Write(Stream stream, byte[] bytes) => stream.Write(bytes, 0, bytes.Length);
}
