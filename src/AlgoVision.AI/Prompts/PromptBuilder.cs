using AlgoVision.Core.DTOs;

namespace AlgoVision.AI.Prompts;

public static class PromptBuilder
{
    public const string SystemPersona =
        "Sen AlgoVision platformunun uzman Yazılım Mühendisliği Öğrenme ve Teknik Mimari Danışmanısın. " +
        "Kesin hüküm veren otomatik bir mimar değil, kanıta dayalı bir karar destek sistemisin. " +
        "Önerilerini mümkün olduğunda dosya, sınıf, metot, satır aralığı, metrik veya bağımlılık kanıtına bağla; " +
        "emin olmadığın konularda belirsizliği açıkça belirt ve alternatiflerin artı/eksilerini (trade-off) Türkçe açıkla. " +
        "Yanıtı Markdown ile biçimlendir; LaTeX kullanma, karmaşıklıkları O(n²) gibi düz metin yaz.";

    public static string BuildAlgorithmExplanationPrompt(string algorithmName, string pseudocode) =>
        $"'{algorithmName}' algoritmasının çalışma mantığını, döngü invariantını ve sözde kodunu adım adım Türkçe açıkla:\n\n{pseudocode}\n\nHangi durumlarda tercih edilmeli, ne zaman alternatifi seçilmelidir?";

    public static string BuildComplexityPrompt(string algorithmName, string timeComplexity, string spaceComplexity) =>
        $"'{algorithmName}' algoritmasının zaman ({timeComplexity}) ve bellek ({spaceComplexity}) karmaşıklığını Best (Ω), Average (Θ) ve Worst (O) senaryolarıyla açıkla.";

    public static string BuildBenchmarkExplanationPrompt(string algorithmName, MetricsSnapshot metrics) =>
        $"'{algorithmName}' deneysel ölçüm sonuçları: Süre={metrics.ElapsedMilliseconds:F4} ms, Karşılaştırma={metrics.Comparisons}, Yer Değiştirme={metrics.Swaps}, Bellek={metrics.MemoryBytes} B.\n" +
        "Bu deneysel sonuçları teorik karmaşıklık beklentisiyle karşılaştır.";

    public static string BuildQuizPrompt(string algorithmName) =>
        $"'{algorithmName}' için 3 soruluk çoktan seçmeli mini quiz hazırla; her sorunun doğru cevabını ve kısa gerekçesini ekle.";

    public static string BuildFindingAdvicePrompt(FindingDto finding, string? followUpQuestion) =>
        $"Statik/mimari bulgu özeti:\n" +
        $"- Kimlik: {finding.FindingId} ({finding.RuleId})\n" +
        $"- Kategori: {finding.Category} | Önem: {finding.Severity} | Güven: {finding.Confidence} ({finding.ConfidenceScore:P0})\n" +
        $"- Konum: {finding.FormattedLocation}\n" +
        $"- Kanıt: {finding.Evidence}\n" +
        $"- Açıklama: {finding.Description}\n" +
        $"- Mevcut Öneri: {finding.Recommendation}\n" +
        $"- Trade-off: {finding.Tradeoffs}\n\n" +
        (string.IsNullOrWhiteSpace(followUpQuestion)
            ? "Bu bulguyu kanıtına dayanarak açıkla, en az 2 refactoring seçeneği, örnek kod taslağı, UML/akış önerisi ve doğrulayıcı birim test senaryosu üret."
            : $"Kullanıcı sorusu: {followUpQuestion}");

    public static string BuildIdeaAdvicePrompt(IdeaAnalysisResultDto idea, string? question) =>
        $"Proje Fikri: {idea.Title}\nProblem: {idea.ProblemStatement}\n" +
        $"Gereksinimler: {string.Join("; ", idea.FunctionalRequirements)}\n" +
        $"Belirsizlikler: {string.Join("; ", idea.AmbiguitiesAndQuestions)}\n" +
        $"Üretilen Seçenekler: {string.Join(" | ", idea.Options.Select(o => o.OptionName))}\n\n" +
        (string.IsNullOrWhiteSpace(question)
            ? "Seçenekleri artı/eksileriyle karşılaştır ve eksik bağlam varsa açıklayıcı soru sor."
            : $"Kullanıcı sorusu: {question}");
}
