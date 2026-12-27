using System.Text.Json;
using AlgoVision.Core.Enums;

namespace AlgoVision.AI.Configuration;

public class AIConfig
{
    public AIProviderType Provider { get; set; } = AIProviderType.OfflineFallback;
    public string ApiKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
    // The "-latest" alias follows the current release, so it keeps working when Google retires a version.
    public string ModelName { get; set; } = "gemini-flash-lite-latest";
    public int TimeoutSeconds { get; set; } = 30;

    public static AIConfig LoadFromEnvironmentOrLocal()
    {
        var config = new AIConfig();

        var geminiEnv = Environment.GetEnvironmentVariable("ALGOVISION_AI_KEY")
                        ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(geminiEnv))
        {
            config.Provider = AIProviderType.Gemini;
            config.ApiKey = geminiEnv.Trim();
            return config;
        }

        var openAiEnv = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (!string.IsNullOrWhiteSpace(openAiEnv))
        {
            config.Provider = AIProviderType.OpenAI;
            config.Endpoint = "https://api.openai.com/v1";
            config.ModelName = "gpt-4o-mini";
            config.ApiKey = openAiEnv.Trim();
            return config;
        }

        var searchPaths = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "appsettings.Local.json"),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.Local.json"),
            "appsettings.Local.json"
        };

        foreach (var path in searchPaths)
        {
            if (!File.Exists(path)) continue;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (!doc.RootElement.TryGetProperty("AI", out var aiSection)) continue;

                if (aiSection.TryGetProperty("Provider", out var provProp) &&
                    Enum.TryParse<AIProviderType>(provProp.GetString(), true, out var parsedProv))
                {
                    config.Provider = parsedProv;
                }

                if (aiSection.TryGetProperty("ApiKey", out var keyProp))
                {
                    var key = keyProp.GetString();
                    if (!string.IsNullOrWhiteSpace(key) && !key.StartsWith("BURAYA_", StringComparison.OrdinalIgnoreCase))
                    {
                        config.ApiKey = key.Trim();
                        if (config.Provider == AIProviderType.OfflineFallback)
                            config.Provider = AIProviderType.Gemini;
                    }
                }

                if (aiSection.TryGetProperty("Endpoint", out var epProp) && !string.IsNullOrWhiteSpace(epProp.GetString()))
                    config.Endpoint = epProp.GetString()!.TrimEnd('/');

                if (aiSection.TryGetProperty("ModelName", out var modelProp) && !string.IsNullOrWhiteSpace(modelProp.GetString()))
                    config.ModelName = modelProp.GetString()!;

                if (aiSection.TryGetProperty("TimeoutSeconds", out var tProp) && tProp.TryGetInt32(out var timeout))
                    config.TimeoutSeconds = Math.Clamp(timeout, 3, 120);

                break;
            }
            catch
            {
                // Ignore malformed local file and retain offline resilience
            }
        }

        return config;
    }
}
