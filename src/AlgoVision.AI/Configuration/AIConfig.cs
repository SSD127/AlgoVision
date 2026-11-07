namespace AlgoVision.AI.Configuration;

public class AIConfig
{
    public string ApiKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
    public string ModelName { get; set; } = "gemini-1.5-flash";
    public int TimeoutSeconds { get; set; } = 15;

    public static AIConfig LoadFromEnvironmentOrLocal()
    {
        var config = new AIConfig();
        var envKey = Environment.GetEnvironmentVariable("ALGOVISION_AI_KEY")
                     ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");

        if (!string.IsNullOrWhiteSpace(envKey))
        {
            config.ApiKey = envKey.Trim();
        }

        return config;
    }
}
