using System.ComponentModel.DataAnnotations;
using TripPlanner.Api.Models.Preferences;

namespace TripPlanner.Api.DTOs.Routes;

public record RouteRequest(
    [Required] TravelMode? Mode,
    [Required, MinLength(2), MaxLength(50)] List<RoutePointDto>? Points
);