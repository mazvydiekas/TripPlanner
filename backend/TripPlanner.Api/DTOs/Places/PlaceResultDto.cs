using TripPlanner.Api.Models;

namespace TripPlanner.Api.DTOs.Places;

public record PlaceResultDto(

    string PlaceId,
    string Name,
    string Address,
    StopCategory Category,
    double Latitude,
    double Longitude,
    int? DistanceMeters);
