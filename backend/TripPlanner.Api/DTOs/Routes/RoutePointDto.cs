using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Api.DTOs.Routes;

public record RoutePointDto(
    [Range(-90, 90)] double Latitude,
    [Range(-180, 180)] double Longitude
);