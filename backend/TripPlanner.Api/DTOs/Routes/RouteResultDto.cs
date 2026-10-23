using TripPlanner.Api.Models.Preferences;

namespace TripPlanner.Api.DTOs.Routes;

public record RouteResultDto(
    TravelMode Mode,
    double DistanceMeters,
    double DurationSeconds,
    List<RouteLegDto> Legs,
    List<double[]> Path
);