namespace TripPlanner.Api.Options;

public class LlmOptions
{
    public const string SectionName = "Llm";
    public string BaseUrl { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
}