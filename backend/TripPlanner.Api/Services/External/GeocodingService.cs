using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Globalization;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.Options;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.External;

public class GeocodingService(
    HttpClient http,
    IOptions<ExternalApisOptions> options,
    IMemoryCache cache,
    ILogger<GeocodingService> logger) : IGeocodingService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    private readonly string _apiKey = options.Value.Geoapify.ApiKey!;

    public async Task<List<GeocodeResultDto>> SearchAsync(string text, CancellationToken ct = default)
    {
        var key = $"geocode:{text.Trim().ToLowerInvariant()}";

        var results = await cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogInformation("Geocoding cache miss for {Text}, calling Geoapify", text);

            var url = $"v1/geocode/search?text={Uri.EscapeDataString(text)}&type=city&format=json&limit=5&apiKey={_apiKey}";

            var response = await http.GetFromJsonAsync<GeoapifyResponse>(url, Json, ct);

            return response?.Results?
                .Select(r => new GeocodeResultDto(
                    Name: r.City ?? r.Formatted ?? text,
                    DisplayName: r.Formatted ?? r.City ?? text,
                    Country: r.Country ?? string.Empty,
                    CountryCode: r.CountryCode?.ToUpperInvariant() ?? string.Empty,
                    Latitude: r.Lat,
                    Longitude: r.Lon))
                .ToList() ?? [];
        });

        return results ?? [];
    }

    // Finds a named place (museum, landmark...) near a city. Unlike SearchAsync, no type=city
    public async Task<List<FoundPlaceDto>> FindPlaceAsync(
        string name, double nearLat, double nearLon, CancellationToken ct = default)
    {
        // City rounded to ~1 km: the same place in the same city shares a cache entry
        var key = string.Create(CultureInfo.InvariantCulture,
            $"findplace:{name.Trim().ToLowerInvariant()}:{nearLat:F2}:{nearLon:F2}");

        var results = await cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogInformation("Find-place cache miss for {Name}, calling Geoapify", name);

            // Geoapify expects lon,lat; only matches within 20 km of the city count
            var url = string.Create(CultureInfo.InvariantCulture,
                $"v1/geocode/search?text={Uri.EscapeDataString(name)}&filter=circle:{nearLon},{nearLat},20000&bias=proximity:{nearLon},{nearLat}&format=json&limit=3&apiKey={_apiKey}");

            var response = await http.GetFromJsonAsync<GeoapifyResponse>(url, Json, ct);

            return response?.Results?
                .Select(r => new FoundPlaceDto(
                    Name: r.Name ?? r.Formatted ?? name,
                    Address: r.Formatted ?? string.Empty,
                    Latitude: r.Lat,
                    Longitude: r.Lon,
                    ResultType: r.ResultType ?? string.Empty))
                .ToList() ?? [];
        });

        return results ?? [];
    }

    // Shape of Geoapify's JSON – used only inside this service
    private record GeoapifyResponse(List<GeoapifyResult>? Results);

    private record GeoapifyResult(
        string? Name,
        string? City,
        string? Formatted,
        string? Country,
        string? CountryCode,
        string? ResultType,
        double Lat,
        double Lon);
}
