using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AlgoVision.AI.Configuration;

namespace AlgoVision.AI.Models;

public interface ILLMProviderAdapter
{
    string ProviderName { get; }

    /// <summary>Sends the earlier turns (Role is "user" or "assistant", oldest first) followed by the new prompt.</summary>
    Task<string> CompleteAsync(string systemPersona, IReadOnlyList<(string Role, string Content)> history, string prompt, CancellationToken cancellationToken);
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

    public async Task<string> CompleteAsync(string systemPersona, IReadOnlyList<(string Role, string Content)> history, string prompt, CancellationToken cancellationToken)
    {
        // The key goes in a header, not the URL, so it cannot end up in logs or error messages.
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_config.Endpoint}/models/{_config.ModelName}:generateContent");
        req.Headers.Add("x-goog-api-key", _config.ApiKey);
        req.Content = JsonContent.Create(new
        {
            systemInstruction = new { parts = new[] { new { text = systemPersona } } },
            contents = history.Append(("user", prompt)).Select(((string Role, string Content) m) => new
            {
                role = m.Role == "assistant" ? "model" : "user",
                parts = new[] { new { text = m.Content } }
            }).ToArray()
        });

        using var response = await _http.SendAsync(req, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        // A blocked answer has no candidates, or a candidate without content.
        if (!json.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0 ||
            !candidates[0].TryGetProperty("content", out var content) || !content.TryGetProperty("parts", out var parts))
            return string.Empty;
        return string.Concat(parts.EnumerateArray().Select(p => p.TryGetProperty("text", out var text) ? text.GetString() : null));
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

    public async Task<string> CompleteAsync(string systemPersona, IReadOnlyList<(string Role, string Content)> history, string prompt, CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{_config.Endpoint}/chat/completions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _config.ApiKey);
        req.Content = JsonContent.Create(new
        {
            model = _config.ModelName,
            messages = history.Prepend(("system", systemPersona)).Append(("user", prompt))
                .Select(((string Role, string Content) m) => new { role = m.Role, content = m.Content })
                .ToArray()
        });

        using var response = await _http.SendAsync(req, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        return json.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
    }
}
