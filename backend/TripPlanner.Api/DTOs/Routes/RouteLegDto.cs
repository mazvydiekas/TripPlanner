namespace TripPlanner.Api.DTOs.Routes;

public record RouteLegDto(
    int FromIndex,
    int ToIndex,
    double DistanceMeters,
    double DurationSeconds
);