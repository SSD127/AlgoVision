using System.Net.Http.Json;
using System.Text.Json;
using AlgoVision.AI.Configuration;
using AlgoVision.AI.Prompts;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.AI.Services;

public class AIService : IAssistantService
{
    private readonly HttpClient _httpClient;
    private readonly AIConfig _config;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_config.ApiKey);

    public AIService(AIConfig? config = null, HttpClient? httpClient = null)
    {
        _config = config ?? AIConfig.LoadFromEnvironmentOrLocal();
        _httpClient = httpClient ?? new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);
    }

    public async Task<AIResponse> SendPromptAsync(AIRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return GenerateFallbackResponse(request.Prompt, request.AlgorithmName);
        }

        try
        {
            var url = $"{_config.Endpoint}/models/{_config.ModelName}:generateContent?key={_config.ApiKey}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = $"{PromptBuilder.SystemPersona}\n\nKullanıcı Talebi: {request.Prompt}" }
                        }
                    }
                }
            };

            var response = await _httpClient.PostAsJsonAsync(url, requestBody, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                return GenerateFallbackResponse(request.Prompt, request.AlgorithmName, $"API Hatası ({response.StatusCode}): {errorBody}");
            }

            var jsonResult = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
            var candidates = jsonResult.GetProperty("candidates");
            if (candidates.GetArrayLength() > 0)
            {
                var candidate = candidates[0];
                var parts = candidate.GetProperty("content").GetProperty("parts");
                if (parts.GetArrayLength() > 0)
                {
                    var text = parts[0].GetProperty("text").GetString() ?? "";
                    return AIResponse.CreateSuccess(text);
                }
            }

            return AIResponse.CreateFailure("AI yanıtı çözümlenemedi.");
        }
        catch (Exception ex)
        {
            // Offline fallback to protect UX
            return GenerateFallbackResponse(request.Prompt, request.AlgorithmName, $"Ağ hatası: {ex.Message}");
        }
    }

    public async Task<AIResponse> ExplainAlgorithmAsync(string algorithmName, string pseudocode, CancellationToken cancellationToken = default)
    {
        var prompt = PromptBuilder.BuildAlgorithmExplanationPrompt(algorithmName, pseudocode);
        return await SendPromptAsync(new AIRequest { Prompt = prompt, AlgorithmName = algorithmName, Pseudocode = pseudocode }, cancellationToken);
    }

    public async Task<AIResponse> ExplainComplexityAsync(string algorithmName, string timeComplexity, string spaceComplexity, CancellationToken cancellationToken = default)
    {
        var prompt = PromptBuilder.BuildComplexityPrompt(algorithmName, timeComplexity, spaceComplexity);
        return await SendPromptAsync(new AIRequest { Prompt = prompt, AlgorithmName = algorithmName }, cancellationToken);
    }

    public async Task<AIResponse> ExplainBenchmarkResultsAsync(string algorithmName, MetricsSnapshot metrics, CancellationToken cancellationToken = default)
    {
        var prompt = PromptBuilder.BuildBenchmarkExplanationPrompt(algorithmName, metrics);
        return await SendPromptAsync(new AIRequest { Prompt = prompt, AlgorithmName = algorithmName, Metrics = metrics }, cancellationToken);
    }

    public async Task<AIResponse> GenerateQuizAsync(string algorithmName, CancellationToken cancellationToken = default)
    {
        var prompt = PromptBuilder.BuildQuizPrompt(algorithmName);
        return await SendPromptAsync(new AIRequest { Prompt = prompt, AlgorithmName = algorithmName }, cancellationToken);
    }

    private static AIResponse GenerateFallbackResponse(string prompt, string? algorithmName, string? networkNotice = null)
    {
        var algo = algorithmName ?? "Seçili Algoritma";
        var prefix = networkNotice != null ? $"[Not: {networkNotice} - Çevrimdışı yerel asistan devrede]\n\n" : "";

        if (prompt.Contains("quiz", StringComparison.OrdinalIgnoreCase))
        {
            return AIResponse.CreateSuccess(prefix +
                $"### 🎓 {algo} Mini Quiz\n\n" +
                $"**Soru 1:** {algo} algoritmasının en kötü durum (Worst Case) zaman karmaşıklığı nedir?\n" +
                $"A) O(1)   B) O(log n)   C) O(n log n)   D) O(n²)\n" +
                $"*Cevap:* Algoritma türüne göre ilgili teorik sınır geçerlidir.\n\n" +
                $"**Soru 2:** {algo} yerinde (in-place) bir algoritma mıdır?\n" +
                $"A) Evet, O(1) ek bellek kullanır   B) Hayır, O(n) ek bellek gerekir\n\n" +
                $"**Soru 3:** Dizi zaten sıralı verildiğinde bu algoritma nasıl davranır?\n" +
                $"A) En iyi durum (Best-case) gerçekleşir   B) En kötü duruma düşebilir\n");
        }

        return AIResponse.CreateSuccess(prefix +
            $"### 🤖 AlgoVision AI Asistanı: {algo}\n\n" +
            $"**Genel Bakış:**\n" +
            $"{algo}, bilgisayar bilimlerinde temel veri işleme ve analiz süreçlerinde sıkça kullanılan temel bir algoritmadır.\n\n" +
            $"**Çalışma Mantığı:**\n" +
            $"1. Girdi elemanları üzerinde kontrollü ve sıralı geçişler yapılır.\n" +
            $"2. Karşılaştırma veya bölme operasyonlarıyla problem boyutu küçültülür.\n" +
            $"3. Her adımda durum invariantı (değişmezliği) korunarak nihai sonuca ulaşılır.\n\n" +
            $"**Öğrenme Tavsiyesi:**\n" +
            $"Simülasyon panelindeki 'Adım İleri' butonunu kullanarak sayaçların ve işaretlenen elemanların nasıl değiştiğini adım adım gözlemleyebilirsiniz.");
    }
}
