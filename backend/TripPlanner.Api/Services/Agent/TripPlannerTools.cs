using System.ComponentModel;
using Microsoft.Extensions.AI;
using TripPlanner.Api.DTOs.Currency;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.DTOs.Routes;
using TripPlanner.Api.DTOs.Weather;
using TripPlanner.Api.Models;
using TripPlanner.Api.Models.Preferences;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.Agent;

// Thin wrappers over the external services; the LLM reads the names and descriptions to decide what to call
public class TripPlannerTools(IGeocodingService geocoding, IPlacesService places, IWeatherService weather,
    IRoutingService routing, IPlaceDetailsService placeDetails, ICurrencyService currency)
{
    private const int MaxWeatherDays = 30;
    private const int MaxRoutePoints = 50;
    private const int MaxDescriptionChars = 300;

    // City for the LLM: DisplayName already contains the name and the country
    public record GeocodeSummary(string DisplayName, string CountryCode, double Latitude, double Longitude);

    // Place for the LLM: no placeId (useless to it) – fewer tokens per round
    public record PlaceSummary(string Name, string Address, StopCategory Category,
                               double Latitude, double Longitude, int? DistanceMeters);

    // Route summary for the LLM: no Path (thousands of coordinates the model doesn't need)
    public record RouteSummary(TravelMode Mode, double TotalKm, int TotalMinutes, List<RouteLegSummary> Legs);
    public record RouteLegSummary(int FromIndex, int ToIndex, double Km, int Minutes);

    // Place details for the LLM: shortened description + photo; Title and PageUrl aren't needed
    public record PlaceDetailsSummary(string Description, string? ImageUrl);

    [Description("Finds a city or place by name and returns its coordinates and country. " +
                "Matches are sorted by relevance: use the first one unless the user named a specific country or region. " +
                "Call this first: the other tools need latitude and longitude.")]
    public async Task<List<GeocodeSummary>> Geocode(
        [Description("City or place name, e.g. 'Porto' or 'Porto, Portugal'")] string text,
        CancellationToken ct)
    {
        var results = await geocoding.SearchAsync(text, ct);
        return results
            .Take(3) // fewer results = fewer tokens
            .Select(r => new GeocodeSummary(r.DisplayName, r.CountryCode, Round(r.Latitude), Round(r.Longitude)))
            .ToList();
    }

    [Description("Finds real places near a point by category (sights, museums, restaurants, cafes, etc.). " +
                 "Returns name, address, coordinates and distance from the point. " +
                 "Call it once per category you need, e.g. Museum, then Restaurant.")]
    public async Task<List<PlaceSummary>> SearchPlaces(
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
        return results
            .Take(10)
            .Select(p => new PlaceSummary(p.Name, p.Address, p.Category,
                Round(p.Latitude), Round(p.Longitude), p.DistanceMeters))
            .ToList();
    }

    [Description("Checks that a specific place you want to suggest (museum, landmark, park, restaurant...) really exists " +
                 "near the trip's city and returns its exact name, address and coordinates. " +
                 "Returns null when it can't be found – then try once with its official or local-language name " +
                 "(e.g. 'Museu de Serralves' instead of 'Serralves'), otherwise drop the place.")]
    public async Task<PlaceSummary?> FindPlace(
        [Description("Name of the place, e.g. 'Livraria Lello'")] string name,
        [Description("Latitude of the trip's city, from geocode")] double cityLatitude,
        [Description("Longitude of the trip's city, from geocode")] double cityLongitude,
        [Description("Kind of place; becomes the stop's category")] StopCategory category,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Place name is required.");

        var results = await geocoding.FindPlaceAsync(name.Trim(), cityLatitude, cityLongitude, ct);
        var place = FirstRealPlace(results);
        if (place is null)
            return null;

        // Same shape as search_places, so the rest of the agent treats both the same way
        return new PlaceSummary(place.Name, place.Address, category,
            Round(place.Latitude), Round(place.Longitude), DistanceMeters: null);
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

    [Description("Gets a short Wikipedia description and photo URL for a specific place, e.g. a sight or museum " +
                 "found with search_places. Returns null when there is no matching article – then just skip it. " +
                 "Use the description for the stop's note and the image URL for its picture.")]
    public async Task<PlaceDetailsSummary?> GetPlaceDetails(
        [Description("Name of the place, exactly as returned by search_places")] string name,
        [Description("Latitude of the place")] double latitude,
        [Description("Longitude of the place")] double longitude,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Place name is required.");

        var details = await placeDetails.GetDetailsAsync(name, latitude, longitude, ct);
        if (details is null)
            return null;

        return new PlaceDetailsSummary(Shorten(details.Description, MaxDescriptionChars), details.ImageUrl);
    }

    // Geoapify always returns *something*: when it can't find the place itself it falls back to
    // the neighbourhood, street or city ("Serralves" → suburb). Only amenity / building is the place.
    private static readonly HashSet<string> RealPlaceTypes = ["amenity", "building"];

    public static FoundPlaceDto? FirstRealPlace(IEnumerable<FoundPlaceDto> results) =>
        results.FirstOrDefault(r => RealPlaceTypes.Contains(r.ResultType));

    // 5 decimals ≈ 1 m – more precision is just extra tokens
    private static double Round(double coordinate) => Math.Round(coordinate, 5);

    // Cuts at the last space before the limit so words aren't split
    private static string Shorten(string text, int maxChars)
    {
        if (text.Length <= maxChars)
            return text;

        var cut = text.LastIndexOf(' ', maxChars);
        return text[..(cut > 0 ? cut : maxChars)] + "…";
    }

    [Description("Converts an amount of money between currencies using today's exchange rate. " +
                 "Use it to express prices or a budget in another currency.")]
    public Task<CurrencyConversionDto> ConvertCurrency(
        [Description("Amount to convert, e.g. 50")] decimal amount,
        [Description("Currency to convert from, 3-letter ISO code, e.g. EUR")] string from,
        [Description("Currency to convert to, 3-letter ISO code, e.g. USD")] string to,
        CancellationToken ct)
    {
        if (amount < 0)
            throw new ArgumentException("Amount cannot be negative.");

        // Models sometimes send "eur" or " EUR"
        from = from.Trim().ToUpperInvariant();
        to = to.Trim().ToUpperInvariant();

        if (from.Length != 3 || to.Length != 3 || !from.All(char.IsAsciiLetter) || !to.All(char.IsAsciiLetter))
            throw new ArgumentException("Currencies must be 3-letter ISO codes, e.g. EUR.");

        return currency.ConvertAsync(amount, from, to, ct);
    }

    public IList<AITool> All() =>
    [
        AIFunctionFactory.Create(Geocode, "geocode"),
        AIFunctionFactory.Create(SearchPlaces, "search_places"),
        AIFunctionFactory.Create(FindPlace, "find_place"),
        AIFunctionFactory.Create(GetWeather, "get_weather"),
        AIFunctionFactory.Create(GetRoute, "get_route"),
        AIFunctionFactory.Create(GetPlaceDetails, "get_place_details"),
        AIFunctionFactory.Create(ConvertCurrency, "convert_currency"),
    ];
}