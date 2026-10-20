using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Api.DTOs.Trips;

public record DayDto(
    int? Id,
    DateOnly Date,
    int Order,
    [MaxLength(200)] string? WeatherSummary,
    [Required] List<StopDto> Stops);
