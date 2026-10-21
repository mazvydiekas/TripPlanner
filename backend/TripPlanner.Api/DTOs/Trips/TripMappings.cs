using TripPlanner.Api.Models;
using TripPlanner.Api.Models.Preferences;

namespace TripPlanner.Api.DTOs.Trips;

public static class TripMappings
{
    public static TripDto ToDto(this Trip trip) =>
        new(trip.Id, trip.Title, trip.City, trip.Latitude, trip.Longitude,
            trip.StartDate, trip.EndDate, trip.LocalCurrency, trip.Preferences,
            trip.OriginalPrompt, trip.CreatedAt,
            trip.Days.OrderBy(d => d.Order).Select(d => d.ToDto()).ToList());

    public static TripSummaryDto ToSummaryDto(this Trip trip) =>
        new(trip.Id, trip.Title, trip.City, trip.StartDate, trip.EndDate,
            trip.DayCount, trip.CreatedAt);

    public static DayDto ToDto(this Day day) =>
        new(day.Id, day.Date, day.Order, day.WeatherSummary,
            day.Stops.OrderBy(s => s.Order).Select(s => s.ToDto()).ToList());

    public static StopDto ToDto(this Stop stop) =>
        new(stop.Id, stop.Name, stop.Latitude, stop.Longitude, stop.Category,
            stop.StartTime, stop.DurationMinutes, stop.Note, stop.EstimatedCost,
            stop.ImageUrl, stop.Order);

    // Request has passed model validation, so required values are present.
    public static Trip ToEntity(this CreateTripRequest request, Guid userId) =>
        new()
        {
            Title = request.Title,
            City = request.City,
            Latitude = request.Latitude!.Value,
            Longitude = request.Longitude!.Value,
            StartDate = request.StartDate!.Value,
            EndDate = request.EndDate!.Value,
            LocalCurrency = request.LocalCurrency?.ToUpperInvariant() ?? "EUR",
            Preferences = request.Preferences ?? new TripPreferences(),
            UserId = userId
        };

    // Creates a new entity; the Id is ignored. Updating existing days/stops
    // must look them up within the trip so ids from other trips are rejected.
    public static Day ToEntity(this DayDto dto) =>
        new()
        {
            Date = dto.Date,
            Order = dto.Order,
            WeatherSummary = dto.WeatherSummary,
            Stops = dto.Stops.Select(s => s.ToEntity()).ToList()
        };

    public static Stop ToEntity(this StopDto dto) =>
        new()
        {
            Name = dto.Name,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            Category = dto.Category,
            StartTime = dto.StartTime,
            DurationMinutes = dto.DurationMinutes,
            Note = dto.Note,
            EstimatedCost = dto.EstimatedCost,
            ImageUrl = dto.ImageUrl,
            Order = dto.Order
        };
}
