namespace TripPlanner.Api.DTOs.Places;

public record GeocodeResultDto(
    string Name,
    string DisplayName,
    string Country,
    string CountryCode,
    double Latitude,
    double Longitude);