namespace TripPlanner.Api.Options;

public class LlmOptions
{
    public const string SectionName = "Llm";
    public string Provider { get; set; } = LlmProviders.OpenAICompatible;
    public string BaseUrl { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
}

public static class LlmProviders
{
    public const string Gemini = "Gemini";
    public const string OpenAICompatible = "OpenAICompatible";
    public const string Anthropic = "Anthropic";
}
