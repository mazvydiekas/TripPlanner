using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Api.DTOs.Trips;

public record UpdateTripRequest(
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(200)] string Title,
    [Required] List<DayDto> Days);