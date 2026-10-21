namespace TripPlanner.Api.DTOs.Trips;

public record TripSummaryDto(
    int Id,
    string Title,
    string City,
    DateOnly StartDate,
    DateOnly EndDate,
    int DayCount,
    DateTime CreatedAt);