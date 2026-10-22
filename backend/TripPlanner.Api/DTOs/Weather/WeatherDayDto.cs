namespace TripPlanner.Api.DTOs.Weather;

public record WeatherDayDto(
    DateOnly Date,
    bool HasForecast,
    string Summary,
    double? TempMaxC,
    double? TempMinC,
    int? PrecipitationProbability
);