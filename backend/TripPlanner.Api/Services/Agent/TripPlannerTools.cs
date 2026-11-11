using System.ComponentModel;
using Microsoft.Extensions.AI;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.DTOs.Weather;
using TripPlanner.Api.Models;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.Agent;

// Thin wrappers over the external services; the LLM reads the names and descriptions to decide what to call
public class TripPlannerTools(IGeocodingService geocoding, IPlacesService places, IWeatherService weather)
{
    private const int MaxWeatherDays = 30;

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

    public IList<AITool> All() =>
    [
        AIFunctionFactory.Create(Geocode, "geocode"),
        AIFunctionFactory.Create(SearchPlaces, "search_places"),
        AIFunctionFactory.Create(GetWeather, "get_weather"),
    ];
}