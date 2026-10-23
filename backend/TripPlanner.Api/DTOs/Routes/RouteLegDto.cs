namespace TripPlanner.Api.DTOs.Routes;

public record RouteLegDto(
    int FromIndex,
    int ToIndex,
    int DistanceMeters,
    double DurationSeconds
);