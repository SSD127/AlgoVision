using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AlgoVision.AI.Configuration;

namespace AlgoVision.AI.Models;

public interface ILLMProviderAdapter
{
    string ProviderName { get; }
    Task<string> CompleteAsync(string systemPersona, string prompt, CancellationToken cancellationToken);
}

public class GeminiProviderAdapter : ILLMProviderAdapter
{
    private readonly HttpClient _http;
    private readonly AIConfig _config;
    public string ProviderName => $"Gemini ({_config.ModelName})";

    public GeminiProviderAdapter(HttpClient http, AIConfig config)
    {
        _http = http;
        _config = config;
    }

    public async Task<string> CompleteAsync(string systemPersona, string prompt, CancellationToken cancellationToken)
    {
        var url = $"{_config.Endpoint}/models/{_config.ModelName}:generateContent?key={_config.ApiKey}";
        var body = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[] { new { text = $"{systemPersona}\n\n{prompt}" } }
                }
            }
        };

        using var response = await _http.PostAsJsonAsync(url, body, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        var candidates = json.GetProperty("candidates");
        if (candidates.GetArrayLength() == 0) return string.Empty;
        var parts = candidates[0].GetProperty("content").GetProperty("parts");
        return parts.GetArrayLength() > 0 ? parts[0].GetProperty("text").GetString() ?? string.Empty : string.Empty;
    }
}

public class OpenAIProviderAdapter : ILLMProviderAdapter
{
    private readonly HttpClient _http;
    private readonly AIConfig _config;
    public string ProviderName => $"OpenAI ({_config.ModelName})";

    public OpenAIProviderAdapter(HttpClient http, AIConfig config)
    {
        _http = http;
        _config = config;
    }

    public async Task<string> CompleteAsync(string systemPersona, string prompt, CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_config.Endpoint}/chat/completions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config.ApiKey);
        req.Content = JsonContent.Create(new
        {
            model = _config.ModelName,
            messages = new[]
            {
                new { role = "system", content = systemPersona },
                new { role = "user", content = prompt }
            }
        });

        using var response = await _http.SendAsync(req, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        return json.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
    }
}
