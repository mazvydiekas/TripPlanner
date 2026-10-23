using System.Globalization;
using System.Net;
using Microsoft.Extensions.Caching.Memory;
using TripPlanner.Api.DTOs.Routes;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Models.Preferences;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.External;

public class RoutingService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<RoutingService> logger) : IRoutingService
{
    private const int MaxPoints = 50;

    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    public async Task<RouteResultDto> GetRouteAsync(
        IReadOnlyList<RoutePointDto> points, TravelMode mode, CancellationToken ct = default)
    {
        if (points.Count < 2)
            throw new BadRequestException("A route needs at least 2 points.");

        if (points.Count > MaxPoints)
            throw new BadRequestException($"A route can have at most {MaxPoints} points.");

        var profile = mode switch
        {
            TravelMode.Walking => "foot-walking",
            TravelMode.Cycling => "cycling-regular",
            TravelMode.Driving => "driving-car",
            _ => throw new BadRequestException($"Travel mode {mode} is not supported for routes.")
        };

        // Rounded to ~1 m – stops are exact places, so only true repeats share an entry
        var key = $"routes:{mode}:" + string.Join("|", points.Select(p =>
            string.Create(CultureInfo.InvariantCulture, $"{p.Latitude:F5},{p.Longitude:F5}")));

        var result = await cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogInformation("Routes cache miss for {Mode} with {Count} points, calling OpenRouteService",
                mode, points.Count);

            // ORS expects [lon, lat] pairs
            var body = new { coordinates = points.Select(p => new[] { p.Longitude, p.Latitude }) };
            HttpResponseMessage response;
            try
            {
                response = await http.PostAsJsonAsync($"v2/directions/{profile}/geojson", body, ct);
            }
            // ORS answers 404 when a point has no road/path within 350 m – that's bad input, not an outage
            catch (ExternalServiceException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                throw new BadRequestException("One of the points is not near a road or path.");
            }

            var data = await response.Content.ReadFromJsonAsync<OrsResponse>(ct);

            var feature = data?.Features?.FirstOrDefault()
                ?? throw new ExternalServiceException("OpenRouteService returned no route.");

            var legs = feature.Properties.Segments
                .Select((s, i) => new RouteLegDto(i, i + 1, s.Distance, s.Duration))
                .ToList();

            // Flip to [lat, lon] for Leaflet
            var path = feature.Geometry.Coordinates
                .Select(c => new[] { c[1], c[0] })
                .ToList();

            return new RouteResultDto(
                Mode: mode,
                DistanceMeters: feature.Properties.Summary.Distance,
                DurationSeconds: feature.Properties.Summary.Duration,
                Legs: legs,
                Path: path);
        });

        return result!;
    }

    // Shape of ORS's GeoJSON – used only inside this service.
    // ORS omits distance/duration when they are 0, so they default to 0 here.
    private record OrsResponse(List<OrsFeature>? Features);

    private record OrsFeature(OrsProperties Properties, OrsGeometry Geometry);

    private record OrsProperties(OrsSummary Summary, List<OrsSegment> Segments);

    private record OrsSummary(double Distance, double Duration);

    private record OrsSegment(double Distance, double Duration);

    private record OrsGeometry(List<double[]> Coordinates);
}
