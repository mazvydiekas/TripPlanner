using System.ComponentModel.DataAnnotations;
using TripPlanner.Api.Models;

namespace TripPlanner.Api.DTOs.Trips;

public record StopDto(
    int? Id,
    [Required, MaxLength(200)] string Name,
    [Range(-90, 90)] double Latitude,
    [Range(-180, 180)] double Longitude,
    StopCategory Category,
    TimeOnly StartTime,
    [Range(0, 1440)] int DurationMinutes,
    [MaxLength(1000)] string? Note,
    [Range(0, 99_999_999.99)] decimal? EstimatedCost,
    [MaxLength(1000)] string? ImageUrl,
    int Order);
