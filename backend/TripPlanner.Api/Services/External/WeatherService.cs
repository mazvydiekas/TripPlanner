using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using TripPlanner.Api.DTOs.Weather;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.External;

public class WeatherService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<WeatherService> logger) : IWeatherService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    // Forecasts change during the day, so keep them shorter than places
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    // Open-Meteo rejects end_date later than today + 15 days
    private const int ForecastDays = 15;

    public async Task<List<WeatherDayDto>> GetDailyForecastAsync(
        double lat, double lon, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lastForecastDay = today.AddDays(ForecastDays);

        // Only the part of the range Open-Meteo can forecast
        var from = start > today ? start : today;
        var to = end < lastForecastDay ? end : lastForecastDay;

        var forecast = from <= to
            ? await GetForecastAsync(lat, lon, from, to, ct)
            : [];

        var days = new List<WeatherDayDto>();
        for (var date = start; date <= end; date = date.AddDays(1))
        {
            days.Add(forecast.TryGetValue(date, out var day)
                ? day
                : new WeatherDayDto(date, false, "No forecast yet", null, null, null));
        }

        return days;
    }

    private async Task<Dictionary<DateOnly, WeatherDayDto>> GetForecastAsync(
        double lat, double lon, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var key = string.Create(CultureInfo.InvariantCulture,
            $"weather:{lat:F2}:{lon:F2}:{from:yyyy-MM-dd}:{to:yyyy-MM-dd}");

        var result = await cache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            logger.LogInformation("Weather cache miss for {Lat},{Lon} {From}–{To}, calling Open-Meteo",
                lat, lon, from, to);

            var url = string.Create(CultureInfo.InvariantCulture,
                $"v1/forecast?latitude={lat}&longitude={lon}&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto&start_date={from:yyyy-MM-dd}&end_date={to:yyyy-MM-dd}");

            var response = await http.GetFromJsonAsync<OpenMeteoResponse>(url, Json, ct);
            var daily = response?.Daily;

            var forecast = new Dictionary<DateOnly, WeatherDayDto>();
            if (daily is null)
                return forecast;

            // Open-Meteo returns parallel arrays: index i in each list is the same day
            for (var i = 0; i < daily.Time.Count; i++)
            {
                var code = daily.WeatherCode.ElementAtOrDefault(i);

                forecast[daily.Time[i]] = new WeatherDayDto(
                    Date: daily.Time[i],
                    HasForecast: true,
                    Summary: code is null ? "Unknown" : WeatherCodes.Describe(code.Value),
                    TempMaxC: daily.TempMax.ElementAtOrDefault(i),
                    TempMinC: daily.TempMin.ElementAtOrDefault(i),
                    PrecipitationProbability: daily.PrecipitationProbability.ElementAtOrDefault(i));
            }

            return forecast;
        });

        return result ?? [];
    }

    // Shape of Open-Meteo's JSON – used only inside this service
    private record OpenMeteoResponse(OpenMeteoDaily? Daily);

    private record OpenMeteoDaily(
        List<DateOnly> Time,
        [property: JsonPropertyName("weather_code")] List<int?> WeatherCode,
        [property: JsonPropertyName("temperature_2m_max")] List<double?> TempMax,
        [property: JsonPropertyName("temperature_2m_min")] List<double?> TempMin,
        [property: JsonPropertyName("precipitation_probability_max")] List<int?> PrecipitationProbability);
}
