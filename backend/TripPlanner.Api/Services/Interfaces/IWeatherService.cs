using TripPlanner.Api.DTOs.Weather;

namespace TripPlanner.Api.Services.Interfaces;

public interface IWeatherService
{
    Task<List<WeatherDayDto>> GetDailyForecastAsync(double lat, double lon, DateOnly start, DateOnly end, CancellationToken ct = default);
}