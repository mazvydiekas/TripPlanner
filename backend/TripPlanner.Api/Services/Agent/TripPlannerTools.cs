using System.ComponentModel;
using Microsoft.Extensions.AI;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.DTOs.Routes;
using TripPlanner.Api.DTOs.Weather;
using TripPlanner.Api.Models;
using TripPlanner.Api.Models.Preferences;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.Agent;

// Thin wrappers over the external services; the LLM reads the names and descriptions to decide what to call
public class TripPlannerTools(IGeocodingService geocoding, IPlacesService places, IWeatherService weather, IRoutingService routing)
{
    private const int MaxWeatherDays = 30;
    private const int MaxRoutePoints = 50;

    // Route summary for the LLM: no Path (thousands of coordinates the model doesn't need)
    public record RouteSummary(TravelMode Mode, double TotalKm, int TotalMinutes, List<RouteLegSummary> Legs);
    public record RouteLegSummary(int FromIndex, int ToIndex, double Km, int Minutes);

    [Description("Finds a city or place by name and returns its coordinates and country. " +
                "Matches are sorted by relevance: use the first one unless the user named a specific country or region. " +
                "Call this first: the other tools need latitude and longitude.")]
    public async Task<List<GeocodeResultDto>> Geocode(
        [Description("City or place name, e.g. 'Porto' or 'Porto, Portugal'")] string text,
        CancellationToken ct)
    {
        var results = await geocoding.SearchAsync(text, ct);
        return results.Take(3).ToList(); // fewer results = fewer tokens
    }

    [Description("Finds real places near a point by category (sights, museums, restaurants, cafes, etc.). " +
                 "Returns name, address, coordinates and distance from the point. " +
                 "Call it once per category you need, e.g. Museum, then Restaurant.")]
    public async Task<List<PlaceResultDto>> SearchPlaces(
        [Description("Latitude of the search center, e.g. from geocode")] double latitude,
        [Description("Longitude of the search center, e.g. from geocode")] double longitude,
        [Description("Kind of place to look for")] StopCategory category,
        [Description("Search radius in meters, 100-5000. Use ~1000 for walking distance, up to 5000 for a whole city.")]
        int radiusMeters,
        CancellationToken ct)
    {
        // The controller's validation doesn't run for tool calls, so clamp instead of failing
        radiusMeters = Math.Clamp(radiusMeters, 100, 5000);

        var results = await places.SearchAsync(latitude, longitude, category, radiusMeters, ct);
        return results.Take(10).ToList();
    }

    [Description("Gets the daily weather forecast (summary, min/max temperature in °C, chance of rain) for a place and date range. " +
                 "Forecasts exist only for about the next 15 days; later days come back with hasForecast = false – " +
                 "then tell the user there is no forecast yet, never invent weather.")]
    public async Task<List<WeatherDayDto>> GetWeather(
        [Description("Latitude of the place, e.g. from geocode")] double latitude,
        [Description("Longitude of the place, e.g. from geocode")] double longitude,
        [Description("First day, format yyyy-MM-dd")] DateOnly startDate,
        [Description("Last day (inclusive), format yyyy-MM-dd")] DateOnly endDate,
        CancellationToken ct)
    {
        // A wrong date range can't be clamped like the radius, so throw a clear message –
        // with IncludeDetailedErrors the model reads it and retries with fixed dates
        if (startDate > endDate)
            throw new ArgumentException("startDate must be on or before endDate.");

        if (endDate.DayNumber - startDate.DayNumber > MaxWeatherDays)
            throw new ArgumentException($"Date range can be at most {MaxWeatherDays} days.");

        return await weather.GetDailyForecastAsync(latitude, longitude, startDate, endDate, ct);
    }

    [Description("Calculates travel distance and time between places in the given order " +
                 "(e.g. the stops of one day). Returns totals and one leg per pair of consecutive points. " +
                 "Supported modes: Walking, Cycling, Driving (PublicTransport is not supported).")]
    public async Task<RouteSummary> GetRoute(
        [Description("Points in visiting order, 2-50, each with latitude and longitude (e.g. from search_places)")]
        List<RoutePointDto> points,
        [Description("How to travel between the points")] TravelMode mode,
        CancellationToken ct)
    {
        // Controller validation ([MinLength], [Range]) doesn't run for tool calls
        if (points is null || points.Count < 2 || points.Count > MaxRoutePoints)
            throw new ArgumentException($"Provide between 2 and {MaxRoutePoints} points.");

        if (mode == TravelMode.PublicTransport)
            throw new ArgumentException("PublicTransport is not supported. Use Walking, Cycling or Driving.");

        var route = await routing.GetRouteAsync(points, mode, ct);

        return new RouteSummary(
            route.Mode,
            Math.Round(route.DistanceMeters / 1000, 2),
            (int)Math.Round(route.DurationSeconds / 60),
            route.Legs.Select(l => new RouteLegSummary(
                l.FromIndex, l.ToIndex,
                Math.Round(l.DistanceMeters / 1000, 2),
                (int)Math.Round(l.DurationSeconds / 60))).ToList());
    }

    public IList<AITool> All() =>
    [
        AIFunctionFactory.Create(Geocode, "geocode"),
        AIFunctionFactory.Create(SearchPlaces, "search_places"),
        AIFunctionFactory.Create(GetWeather, "get_weather"),
        AIFunctionFactory.Create(GetRoute, "get_route"),
    ];
}