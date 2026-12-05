using System.ComponentModel;
using TripPlanner.Api.Models;

namespace TripPlanner.Api.DTOs.Agent;

public record AgentPlan(
    [property: Description("Short answer for the user: a summary of the plan, or why there is no plan (off-topic, place not found, data not available).")]
    string Message,
    [property: Description("Short trip title, e.g. \"One day in Porto\". Null if there is no plan.")]
    string? Title,
    [property: Description("Destination city name as returned by geocode. Null if there is no plan.")]
    string? City,
    [property: Description("City latitude from geocode. Null if there is no plan.")]
    double? Latitude,
    [property: Description("City longitude from geocode. Null if there is no plan.")]
    double? Longitude,
    [property: Description("ISO 4217 code of the currency used at the destination, e.g. EUR. Null if there is no plan.")]
    string? LocalCurrency,
    [property: Description("The itinerary, one entry per day in order. Empty if there is no plan.")]
    List<AgentDay> Days);

public record AgentDay(
    DateOnly Date,
    [property: Description("Only from get_weather, otherwise null.")]
    string? WeatherSummary,
    [property: Description("Stops in visiting order.")]
    List<AgentStop> Stops);

public record AgentStop(
    [property: Description("Exact name as returned by find_place or search_places.")]
    string Name,
    double Latitude,
    double Longitude,
    StopCategory Category,
    [property: Description("Local time, 24-hour HH:mm, e.g. 09:30.")]
    string StartTime,
    int DurationMinutes,
    string? Note,
    [property: Description("Only from tool data, otherwise null.")]
    decimal? EstimatedCost,
    [property: Description("Image URL from get_place_details, otherwise null.")]
    string? ImageUrl);