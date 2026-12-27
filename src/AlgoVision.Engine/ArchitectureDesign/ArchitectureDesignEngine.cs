using System.Text.RegularExpressions;
using AlgoVision.Analysis.Contracts.Models;
using AlgoVision.Analysis.Contracts.Responses;

namespace AlgoVision.Engine.ArchitectureDesign;

/// <summary>
/// Evaluates static analysis output using deterministic SOLID, pattern, dependency,
/// complexity, and security heuristics. Produces evidence-backed findings with separated
/// Severity and Confidence levels.
/// </summary>
public class ArchitectureDesignEngine
{
    private static readonly Regex SecretRx = new(@"(?:api[_-]?key|secret|password|token)\s*[:=]\s*[""']([A-Za-z0-9_\-]{12,})[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SqlConcatRx = new(@"(?:SELECT|INSERT|UPDATE|DELETE)\b[^;\n]*\+\s*[A-Za-z_]", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex UnsafeExecRx = new(@"\b(?:Process\.Start|eval\s*\(|exec\s*\(|subprocess\.(?:run|Popen)\s*\([^)]*shell\s*=\s*True)", RegexOptions.Compiled);
    private static readonly Regex SwitchSprawlRx = new(@"\bswitch\s*\(|\bcase\s+", RegexOptions.Compiled);

    public void EvaluateRules(AnalysisResponse analysis, IReadOnlyList<SafeSourceFile>? sourceFiles = null)
    {
        var fileMap = sourceFiles?.ToDictionary(f => f.RelativePath, f => f.Content, StringComparer.OrdinalIgnoreCase);
        int findingSeq = analysis.Findings.Count + 1;

        void AddFinding(
            string category,
            string title,
            string description,
            string filePath,
            string? className,
            string? methodName,
            int? startLine,
            int? endLine,
            string evidence,
            string severity,
            string confidence,
            double confidenceScore,
            string recommendation,
            string tradeoffs,
            string ruleId)
        {
            if (analysis.Findings.Any(f => f.RuleId == ruleId && f.Location.FilePath == filePath && f.Location.MethodName == methodName))
                return;

            analysis.Findings.Add(new FindingContract
            {
                FindingId = $"F-{findingSeq++:D4}",
                Category = category,
                Title = title,
                Description = description,
                Location = new FindingLocationModel
                {
                    FilePath = filePath,
                    ClassName = className,
                    MethodName = methodName,
                    StartLine = startLine,
                    EndLine = endLine
                },
                Evidence = evidence,
                Severity = severity,
                Confidence = confidence,
                ConfidenceScore = confidenceScore,
                Recommendation = recommendation,
                Tradeoffs = tradeoffs,
                RuleId = ruleId
            });
        }

        // 1. Complexity & SOLID / SRP / OCP rules over files and methods
        foreach (var file in analysis.Files)
        {
            if (file.LineCount > 350 || file.Methods.Count > 12)
            {
                AddFinding(
                    "SOLID",
                    "Tek Sorumluluk İlkesi (SRP) İhlali Riski / Büyük Sınıf",
                    $"Dosya {file.LineCount} satır ve {file.Methods.Count} metot içeriyor; birden fazla sorumluluk tek modülde toplanmış olabilir.",
                    file.FilePath,
                    file.Classes.FirstOrDefault(),
                    null,
                    1,
                    file.LineCount,
                    $"LineCount={file.LineCount}, MethodCount={file.Methods.Count}, Hotspot={file.HotspotScore}",
                    file.LineCount > 550 ? "High" : "Medium",
                    "High",
                    0.88,
                    "Sınıfı/modülü iş sorumluluklarına göre daha küçük servis veya yardımcı sınıflara bölün.",
                    "Aşırı parçalamak küçük dosyalarda gezinme maliyetini artırabilir; yalnızca bağımsız sorumlulukları ayırın.",
                    "ARCH-SRP-001");
            }

            foreach (var m in file.Methods)
            {
                if (m.CyclomaticComplexity > 10)
                {
                    AddFinding(
                        "Complexity",
                        $"Yüksek Siklomatik Karmaşıklık: {m.Name}",
                        $"Metot çok sayıda dallanma içeriyor (McCabe={m.CyclomaticComplexity}), test ve bakım maliyeti yükselir.",
                        file.FilePath,
                        m.ClassName,
                        m.Name,
                        m.StartLine,
                        m.EndLine,
                        $"McCabe={m.CyclomaticComplexity}, Lines={m.LineCount}, Nesting={m.NestingDepth}",
                        m.CyclomaticComplexity > 50 ? "Critical" : m.CyclomaticComplexity > 20 ? "High" : "Medium",
                        "High",
                        0.93,
                        "Erken dönüş (early return), yardımcı metotlara bölme veya Strategy deseni ile dallanmaları azaltın.",
                        "Ek metot veya strateji sınıfları kısa vadede sınıf sayısını artırır.",
                        "METRIC-CC-001");
                }

                if (m.ParameterCount >= 5)
                {
                    AddFinding(
                        "Maintainability",
                        $"Uzun Parametre Listesi: {m.Name}",
                        $"Metot {m.ParameterCount} parametre alıyor; imza değişikliği çağrı noktalarını kırılgan hale getirir.",
                        file.FilePath,
                        m.ClassName,
                        m.Name,
                        m.StartLine,
                        m.EndLine,
                        $"ParameterCount={m.ParameterCount}",
                        "Low",
                        "High",
                        0.90,
                        "İlişkili parametreleri bir Request/Options DTO nesnesinde toplayın.",
                        "Ek bir DTO tipi tanımlamayı gerektirir.",
                        "MAINT-PARAMS-001");
                }
            }

            if (fileMap != null && fileMap.TryGetValue(file.FilePath, out var content))
            {
                EvaluateContentHeuristics(file, content, AddFinding);
            }
        }

        // 2. Dependency cycles & layer violations
        foreach (var cycle in analysis.DependencyGraph.Cycles)
        {
            var chain = string.Join(" -> ", cycle);
            AddFinding(
                "Dependency",
                "Döngüsel Modül Bağımlılığı",
                $"Modüller arasında döngüsel bağımlılık tespit edildi: {chain}",
                cycle.First(),
                null,
                null,
                null,
                null,
                $"Cycle=[{chain}]",
                "High",
                "High",
                0.92,
                "Ortak sözleşmeleri Core/Contracts katmanına çıkarıp Dependency Inversion (arayüz) ile döngüyü kırın.",
                "Ek arayüz tanımları ilk kurulumu biraz uzatır ancak derleme ve test izolasyonunu iyileştirir.",
                "DEP-CYCLE-001");
        }

        foreach (var edge in analysis.DependencyGraph.Edges)
        {
            var srcNode = analysis.DependencyGraph.Nodes.FirstOrDefault(n => n.Id == edge.Source);
            var dstNode = analysis.DependencyGraph.Nodes.FirstOrDefault(n => n.Id == edge.Target);
            if (srcNode?.Layer == "Presentation" && dstNode?.Layer == "DataAccess")
            {
                AddFinding(
                    "Architecture",
                    "Katman İhlali: UI Doğrudan Veri Erişimine Bağlı",
                    $"Sunum modülü ({edge.Source}) iş/uygulama katmanını atlayarak doğrudan veri erişim katmanına ({edge.Target}) bağımlı.",
                    edge.Source,
                    null,
                    null,
                    null,
                    null,
                    $"Edge: {edge.Source} (Presentation) -> {edge.Target} (DataAccess)",
                    "High",
                    "Medium",
                    0.78,
                    "UI yalnızca Application/Business servis sözleşmelerini çağırmalıdır; Composition Root hariç DbContext referansını kaldırın.",
                    "Servis katmanı ek çağrı katmanı ekler ancak iş kurallarını test edilebilir kılar.",
                    "ARCH-LAYER-001");
            }
        }

        analysis.Metrics.QualityScore = CalculateQualityScore(analysis.Findings, analysis.Metrics.TotalLines);
        analysis.Metrics.HotspotFunctions = RankFunctions(analysis.Files);
    }

    /// <summary>
    /// 100 minus the weighted findings per 1000 lines, so a large project is not penalised for its size.
    /// Each finding counts by severity (Critical 15, High 9, Medium 4.5, Low 1.5) times its detection confidence.
    /// Projects under 1000 lines are treated as 1000 lines.
    /// </summary>
    public static double CalculateQualityScore(IEnumerable<FindingContract> findings, int totalLines)
    {
        var weighted = findings.Sum(f => f.ConfidenceScore * f.Severity switch
        {
            "Critical" => 15.0,
            "High" => 9.0,
            "Medium" => 4.5,
            "Low" => 1.5,
            _ => 0.5
        });
        return Math.Round(Math.Clamp(100.0 - weighted / Math.Max(1.0, totalLines / 1000.0), 0.0, 100.0), 1);
    }

    private const int MaxHotspotFunctions = 100;
    private static readonly string[] RiskLevels = { "low", "moderate", "high", "critical" };

    private static List<FunctionHotspotModel> RankFunctions(IEnumerable<FileAstSummaryModel> files) =>
        files.SelectMany(file => file.Methods.Select(m => new FunctionHotspotModel
            {
                Function = m.ClassName == null ? m.Name : $"{m.ClassName}.{m.Name}",
                FilePath = file.FilePath,
                StartLine = m.StartLine,
                LineCount = m.LineCount,
                CyclomaticComplexity = m.CyclomaticComplexity,
                NestingDepth = m.NestingDepth,
                ParameterCount = m.ParameterCount,
                HalsteadVolume = m.HalsteadVolume,
                // The local analyzer has no Halstead per function, so only the McCabe bands apply there.
                RiskLevel = m.RiskLevel.Length > 0 ? m.RiskLevel
                    : m.CyclomaticComplexity > 50 ? "critical" : m.CyclomaticComplexity > 20 ? "high" : m.CyclomaticComplexity > 10 ? "moderate" : "low"
            }))
            .OrderByDescending(f => Array.IndexOf(RiskLevels, f.RiskLevel))
            .ThenByDescending(f => f.CyclomaticComplexity)
            .ThenByDescending(f => f.HalsteadVolume)
            .Take(MaxHotspotFunctions)
            .ToList();

    private static void EvaluateContentHeuristics(
        FileAstSummaryModel file,
        string content,
        Action<string, string, string, string, string?, string?, int?, int?, string, string, string, double, string, string, string> addFinding)
    {
        var lines = content.Replace("\r\n", "\n").Split('\n');

        // OCP / Strategy candidate via switch density
        int caseCount = SwitchSprawlRx.Matches(content).Count;
        if (caseCount >= 6)
        {
            addFinding(
                "Pattern",
                "Strategy / Polymorphism Deseni Adayı (Yoğun Switch/Case)",
                $"Dosyada {caseCount} adet switch/case dallanması bulunuyor; yeni tür eklendikçe mevcut kodun değiştirilmesi gerekebilir (OCP riski).",
                file.FilePath,
                file.Classes.FirstOrDefault(),
                null,
                1,
                lines.Length,
                $"Switch/Case matches={caseCount}",
                "Medium",
                "Medium",
                0.72,
                "Değişken davranışları ortak bir arayüz altında Strategy sınıflarına veya Factory haritasına ayırın.",
                "Sadece 2-3 sabit durum varsa desen eklemek gereksiz karmaşıklık yaratabilir.",
                "PATTERN-OCP-001");
        }

        for (int i = 0; i < lines.Length; i++)
        {
            int lineNo = i + 1;
            var line = lines[i];

            if (SecretRx.IsMatch(line) && !line.Contains("BURAYA_", StringComparison.OrdinalIgnoreCase) && !line.Contains("example", StringComparison.OrdinalIgnoreCase))
            {
                addFinding(
                    "Security",
                    "Olası Sabit Kodlanmış Gizli Anahtar / Parola",
                    "Kaynak kod içinde sabit string olarak tanımlanmış anahtar/parola deseni saptandı (statik regex eşleşmesi; sahte pozitif olabilir).",
                    file.FilePath,
                    null,
                    null,
                    lineNo,
                    lineNo,
                    $"Line {lineNo}: Secret assignment pattern detected (değer maskelendi).",
                    "Critical",
                    "Low",
                    0.52,
                    "Gizli anahtarları ortam değişkenine veya .gitignore altındaki yerel yapılandırmaya taşıyın.",
                    "Test veya örnek metinlerde yanlış pozitif üretebilir; insan doğrulaması gerekir.",
                    "SEC-SECRET-001");
            }

            if (SqlConcatRx.IsMatch(line))
            {
                addFinding(
                    "Security",
                    "SQL String Birleştirme Riski (SQL Injection Adayı)",
                    "SQL ifadesi değişkenlerle doğrudan string birleştirme yoluyla oluşturuluyor olabilir.",
                    file.FilePath,
                    null,
                    null,
                    lineNo,
                    lineNo,
                    $"Line {lineNo}: SQL keyword with '+' concatenation",
                    "High",
                    "Medium",
                    0.65,
                    "Parametreli sorgular veya EF Core LINQ parametre bağlama kullanın.",
                    "Sabit tablo adı birleştirmelerinde false positive olabilir.",
                    "SEC-SQLI-001");
            }

            if (UnsafeExecRx.IsMatch(line))
            {
                addFinding(
                    "Security",
                    "Harici Süreç / Dinamik Kod Çalıştırma Çağrısı",
                    "Process.Start, eval, exec veya shell=True içeren çağrı tespit edildi.",
                    file.FilePath,
                    null,
                    null,
                    lineNo,
                    lineNo,
                    $"Line {lineNo}: Unsafe execution API match",
                    "High",
                    "Medium",
                    0.68,
                    "Kullanıcı girdisini doğrudan kabuk/eval akışına vermeyin; izin listesi ve güvenli API kullanın.",
                    "Sabit sistem komutlarında risk düşüktür ancak girdi doğrulama zorunludur.",
                    "SEC-EXEC-001");
            }
        }
    }
}
