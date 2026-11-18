using System.ComponentModel;
using TripPlanner.Api.Models;

namespace TripPlanner.Api.DTOs.Agent;

public record AgentPlan(
    [property: Description("Short answer for the user: a summary of the plan, or why there is no plan (off-topic, place not found, data not available).")]
    string Message,
    [property: Description("The itinerary, one entry per day in order. Empty if there is no plan.")]
    List<AgentDay> Days);

public record AgentDay(
    DateOnly Date,
    [property: Description("Only from get_weather, otherwise null.")]
    string? WeatherSummary,
    [property: Description("Stops in visiting order.")]
    List<AgentStop> Stops);

public record AgentStop(
    [property: Description("Exact name as returned by search_places.")]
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