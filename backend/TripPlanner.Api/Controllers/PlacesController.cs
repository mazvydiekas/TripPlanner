using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PlacesController(IGeocodingService geocodingService) : ControllerBase
{
    [HttpGet("geocode")]
    public async Task<ActionResult<List<GeocodeResultDto>>> Geocode(
        [FromQuery] string text, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < 2)
            throw new BadRequestException("Search text must be at least 2 characters.");

        return Ok(await geocodingService.SearchAsync(text.Trim(), ct));
    }
}