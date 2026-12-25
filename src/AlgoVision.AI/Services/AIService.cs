using AlgoVision.AI.Configuration;
using AlgoVision.AI.Models;
using AlgoVision.AI.Prompts;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.AI.Services;

public class AIService : IAssistantService
{
    private readonly AIConfig _config;
    private readonly HttpClient _httpClient;
    private readonly ILLMProviderAdapter? _adapter;

    public bool IsConfigured => _adapter != null && !string.IsNullOrWhiteSpace(_config.ApiKey);
    public string ActiveProviderName => _adapter?.ProviderName ?? "OfflineFallback";

    public AIService(AIConfig? config = null, HttpClient? httpClient = null)
    {
        _config = config ?? AIConfig.LoadFromEnvironmentOrLocal();
        _httpClient = httpClient ?? new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);

        if (!string.IsNullOrWhiteSpace(_config.ApiKey))
        {
            _adapter = _config.Provider switch
            {
                AIProviderType.OpenAI => new OpenAIProviderAdapter(_httpClient, _config),
                AIProviderType.Gemini => new GeminiProviderAdapter(_httpClient, _config),
                _ => null
            };
        }
    }

    public async Task<AIResponse> SendPromptAsync(AIRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured || _adapter == null)
        {
            return BuildOfflineFallback(request, null);
        }

        try
        {
            var enrichedPrompt = string.IsNullOrWhiteSpace(request.EvidenceContext)
                ? request.Prompt
                : $"[Kanıt Bağlamı]\n{request.EvidenceContext}\n\n[İstek]\n{request.Prompt}";

            var content = await _adapter.CompleteAsync(PromptBuilder.SystemPersona, enrichedPrompt, cancellationToken);
            if (string.IsNullOrWhiteSpace(content))
            {
                return BuildOfflineFallback(request, "Model boş yanıt döndürdü");
            }

            return AIResponse.CreateSuccess(content, _adapter.ProviderName, isFallback: false);
        }
        catch (TaskCanceledException)
        {
            return BuildOfflineFallback(request, "İstek zaman aşımına uğradı");
        }
        catch (Exception ex)
        {
            return BuildOfflineFallback(request, $"Sağlayıcı erişim hatası: {ex.Message}");
        }
    }

    public Task<AIResponse> ExplainAlgorithmAsync(string algorithmName, string pseudocode, CancellationToken cancellationToken = default) =>
        SendPromptAsync(new AIRequest
        {
            Prompt = PromptBuilder.BuildAlgorithmExplanationPrompt(algorithmName, pseudocode),
            AlgorithmName = algorithmName,
            Pseudocode = pseudocode,
            ContextType = AdvisorContextType.Algorithm
        }, cancellationToken);

    public Task<AIResponse> ExplainComplexityAsync(string algorithmName, string timeComplexity, string spaceComplexity, CancellationToken cancellationToken = default) =>
        SendPromptAsync(new AIRequest
        {
            Prompt = PromptBuilder.BuildComplexityPrompt(algorithmName, timeComplexity, spaceComplexity),
            AlgorithmName = algorithmName,
            ContextType = AdvisorContextType.Algorithm
        }, cancellationToken);

    public Task<AIResponse> ExplainBenchmarkResultsAsync(string algorithmName, MetricsSnapshot metrics, CancellationToken cancellationToken = default) =>
        SendPromptAsync(new AIRequest
        {
            Prompt = PromptBuilder.BuildBenchmarkExplanationPrompt(algorithmName, metrics),
            AlgorithmName = algorithmName,
            Metrics = metrics,
            ContextType = AdvisorContextType.Benchmark
        }, cancellationToken);

    public Task<AIResponse> GenerateQuizAsync(string algorithmName, CancellationToken cancellationToken = default) =>
        SendPromptAsync(new AIRequest
        {
            Prompt = PromptBuilder.BuildQuizPrompt(algorithmName),
            AlgorithmName = algorithmName,
            ContextType = AdvisorContextType.Algorithm
        }, cancellationToken);

    public Task<AIResponse> ExplainFindingAsync(FindingDto finding, string? followUpQuestion = null, CancellationToken cancellationToken = default) =>
        SendPromptAsync(new AIRequest
        {
            Prompt = PromptBuilder.BuildFindingAdvicePrompt(finding, followUpQuestion),
            ContextType = AdvisorContextType.RepositoryFinding,
            EvidenceContext = $"Finding={finding.FindingId} | Location={finding.FormattedLocation} | Evidence={finding.Evidence}"
        }, cancellationToken);

    public Task<AIResponse> AdviseOnIdeaAsync(IdeaAnalysisResultDto idea, string? question = null, CancellationToken cancellationToken = default) =>
        SendPromptAsync(new AIRequest
        {
            Prompt = PromptBuilder.BuildIdeaAdvicePrompt(idea, question),
            ContextType = AdvisorContextType.IdeaSession,
            EvidenceContext = $"Idea={idea.Title} | Options={idea.Options.Count}"
        }, cancellationToken);

    private static AIResponse BuildOfflineFallback(AIRequest request, string? notice)
    {
        var header = notice != null
            ? $"[Not: {notice} — Yerel Çevrimdışı Danışman Devrede]\n\n"
            : "[Çevrimdışı Yerel Danışman Modu — API anahtarı tanımlandığında canlı LLM bağlanır]\n\n";

        if (request.ContextType == AdvisorContextType.RepositoryFinding && !string.IsNullOrWhiteSpace(request.EvidenceContext))
        {
            return AIResponse.CreateSuccess(header +
                $"### Kanıta Dayalı Bulgu Açıklaması\n" +
                $"**Dayanak:** `{request.EvidenceContext}`\n\n" +
                $"1. **Neden Önemli?** Tespit edilen metrik veya bağımlılık ihlali bakım maliyetini ve değişiklik riskini artırır.\n" +
                $"2. **Refactoring Seçenekleri:**\n" +
                $"   - *Seçenek A (Düşük Risk):* Uzun/karmaşık metodu tek sorumluluklu yardımcı metotlara bölün.\n" +
                $"   - *Seçenek B (Mimari):* Somut bağımlılığı arayüz arkasına taşıyarak Dependency Injection uygulayın.\n" +
                $"3. **Doğrulama Testi:** Değişiklik öncesi mevcut davranışı kilitleyen birim testi yazıp sonrasında regresyon çalıştırın.\n" +
                $"4. **Güven Sınırı:** Bu değerlendirme statik kural çıktısına dayanır; çalışma zamanı davranışı testlerle doğrulanmalıdır.",
                "OfflineFallback", isFallback: true);
        }

        if (request.ContextType == AdvisorContextType.IdeaSession)
        {
            return AIResponse.CreateSuccess(header +
                $"### Mimari Danışman Değerlendirmesi\n" +
                $"Mevcut fikriniz için Modüler Monolit başlangıç mimarisi, düşük operasyonel yükü ve ileride servise ayrılabilme esnekliği nedeniyle güvenli ilk tercihtir.\n" +
                $"Eşzamanlı kullanıcı sayısı, veri boyutu ve hedef platform netleştiğinde seçenekler arasındaki trade-off dengesi yeniden değerlendirilmelidir.",
                "OfflineFallback", isFallback: true);
        }

        var algo = request.AlgorithmName ?? "Algoritma";
        if (request.Prompt.Contains("quiz", StringComparison.OrdinalIgnoreCase))
        {
            return AIResponse.CreateSuccess(header +
                $"### {algo} Mini Quiz\n\n" +
                $"1. {algo} için Best / Average / Worst durumları arasındaki fark hangi girdi koşulundan kaynaklanır?\n" +
                $"2. Ek bellek (Space Complexity) kullanımı veri boyutu N büyüdükçe nasıl değişir?\n" +
                $"3. Bu algoritmanın gerçek bir projede alternatifi ne zaman seçilmelidir?",
                "OfflineFallback", isFallback: true);
        }

        return AIResponse.CreateSuccess(header +
            $"### {algo} Analiz ve Öğrenme Özeti\n" +
            $"- **Çalışma Mantığı:** Adım adım simülasyonda karşılaştırma ve veri hareketlerini sayaçlarla takip edebilirsiniz.\n" +
            $"- **Karmaşıklık Notu:** Teorik Big O / Omega / Theta sınırları ile Benchmark ekranındaki deneysel süreleri farklı dağılımlarda (Rastgele, Sıralı, Ters Sıralı) karşılaştırın.\n" +
            $"- **Mühendislik İpucu:** Algoritma seçimi veri boyutu, bellek sınırı ve erişim örüntüsüne göre yapılmalıdır.",
            "OfflineFallback", isFallback: true);
    }
}
