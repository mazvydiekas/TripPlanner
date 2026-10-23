namespace TripPlanner.Api.Options;

public class ExternalApisOptions
{
    public const string SectionName = "ExternalApis";

    public ApiSettings Geoapify { get; set; } = new();
    public ApiSettings OpenRouteService { get; set; } = new();
    public ApiSettings OpenMeteo { get; set; } = new();
    public ApiSettings Frankfurter { get; set; } = new();
    public ApiSettings Wikipedia { get; set; } = new();
}

public class ApiSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
}