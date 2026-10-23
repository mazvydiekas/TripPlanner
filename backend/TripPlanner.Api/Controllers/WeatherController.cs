using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Api.DTOs.Weather;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class WeatherController(IWeatherService weatherService) : ControllerBase
{
    private const int MaxDays = 30;

    [HttpGet]
    public async Task<ActionResult<List<WeatherDayDto>>> GetForecast(
        [FromQuery] double lat,
        [FromQuery] double lon,
        [FromQuery] DateOnly start,
        [FromQuery] DateOnly end,
        CancellationToken ct)
    {
        if (lat is < -90 or > 90)
            throw new BadRequestException("Latitude must be between -90 and 90.");

        if (lon is < -180 or > 180)
            throw new BadRequestException("Longitude must be between -180 and 180.");

        if (start > end)
            throw new BadRequestException("Start date must be on or before end date.");

        if (end.DayNumber - start.DayNumber > MaxDays)
            throw new BadRequestException($"Date range can be at most {MaxDays} days.");

        return Ok(await weatherService.GetDailyForecastAsync(lat, lon, start, end, ct));
    }
}