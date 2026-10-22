using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Models;
using TripPlanner.Api.Options;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.External;

public class PlacesService(
    HttpClient http,
    IOptions<ExternalApisOptions> options,
    IMemoryCache cache,
    ILogger<PlacesService> logger) : IPlacesService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    private readonly string _apiKey = options.Value.Geoapify.ApiKey!;

    public async Task<List<PlaceResultDto>> SearchAsync(
        double lat, double lon, StopCategory category, int radiusMeters, CancellationToken ct = default)
    {
        var geoCategories = GeoapifyCategories.ToGeoapify(category)
            ?? throw new BadRequestException($"Category {category} is not searchable.");

        // Rounded to ~100 m so nearly identical points share a cache entry
        var key = string.Create(CultureInfo.InvariantCulture,
            $"places:{category}:{lat:F3}:{lon:F3}:{radiusMeters}");

        var results = await cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogInformation("Places cache miss for {Category} near {Lat},{Lon}, calling Geoapify",
                category, lat, lon);

            // Geoapify expects lon,lat order; invariant culture keeps "." as decimal separator
            var url = string.Create(CultureInfo.InvariantCulture,
                $"v2/places?categories={geoCategories}&filter=circle:{lon},{lat},{radiusMeters}&bias=proximity:{lon},{lat}&limit=20&apiKey={_apiKey}");

            var response = await http.GetFromJsonAsync<GeoapifyPlacesResponse>(url, Json, ct);

            return response?.Features?
                .Select(f => f.Properties)
                .Where(p => p is not null && !string.IsNullOrWhiteSpace(p.Name))
                .Select(p => new PlaceResultDto(
                    PlaceId: p!.PlaceId ?? string.Empty,
                    Name: p.Name!,
                    Address: p.Formatted ?? string.Empty,
                    Category: category,
                    Latitude: p.Lat,
                    Longitude: p.Lon,
                    DistanceMeters: p.Distance))
                .ToList() ?? [];
        });

        return results ?? [];
    }

    // Shape of Geoapify's GeoJSON – used only inside this service
    private record GeoapifyPlacesResponse(List<GeoapifyFeature>? Features);

    private record GeoapifyFeature(GeoapifyPlaceProperties? Properties);

    private record GeoapifyPlaceProperties(
        string? PlaceId,
        string? Name,
        string? Formatted,
        double Lat,
        double Lon,
        int? Distance);
}
