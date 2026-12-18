using System.Text.Json;

namespace AlgoVision.AI.Configuration;

public class AIConfig
{
    public string ApiKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
    public string ModelName { get; set; } = "gemini-1.5-flash";
    public int TimeoutSeconds { get; set; } = 15;

    /// <summary>
    /// Önce ortam değişkenlerine, sonra appsettings.Local.json dosyasına bakar.
    /// Hiçbiri yoksa boş config döner — AI fallback modu devreye girer.
    /// </summary>
    public static AIConfig LoadFromEnvironmentOrLocal()
    {
        var config = new AIConfig();

        // 1. Ortam değişkeni
        var envKey = Environment.GetEnvironmentVariable("ALGOVISION_AI_KEY")
                     ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");

        if (!string.IsNullOrWhiteSpace(envKey))
        {
            config.ApiKey = envKey.Trim();
            return config;
        }

        // 2. appsettings.Local.json — UI proje klasörü veya çalışma dizini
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
                var json = File.ReadAllText(path);
                using var doc = JsonDocument.Parse(json);

                if (doc.RootElement.TryGetProperty("AI", out var aiSection))
                {
                    if (aiSection.TryGetProperty("ApiKey", out var keyProp))
                    {
                        var key = keyProp.GetString();
                        if (!string.IsNullOrWhiteSpace(key) && key != "BURAYA_GEMINI_API_KEY_YAZ")
                            config.ApiKey = key.Trim();
                    }

                    if (aiSection.TryGetProperty("ModelName", out var modelProp))
                    {
                        var model = modelProp.GetString();
                        if (!string.IsNullOrWhiteSpace(model))
                            config.ModelName = model;
                    }

                    if (aiSection.TryGetProperty("TimeoutSeconds", out var timeoutProp))
                        config.TimeoutSeconds = timeoutProp.GetInt32();
                }
                break;
            }
            catch
            {
                // Bozuk JSON — devam et
            }
        }

        return config;
    }
}
