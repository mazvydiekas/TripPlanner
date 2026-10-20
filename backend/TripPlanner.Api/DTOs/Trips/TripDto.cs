using TripPlanner.Api.Models.Preferences;

namespace TripPlanner.Api.DTOs.Trips;

public record TripDto(
    int Id,
    string Title,
    string City,
    double Latitude,
    double Longitude,
    DateOnly StartDate,
    DateOnly EndDate,
    string LocalCurrency,
    TripPreferences Preferences,
    string? OriginalPrompt,
    DateTime CreatedAt,
    List<DayDto> Days);