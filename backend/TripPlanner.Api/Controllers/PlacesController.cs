using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Models;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PlacesController(IGeocodingService geocodingService, IPlacesService placesService, IPlaceDetailsService placeDetailsService) : ControllerBase
{
    [HttpGet("geocode")]
    public async Task<ActionResult<List<GeocodeResultDto>>> Geocode(
        [FromQuery] string text, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < 2)
            throw new BadRequestException("Search text must be at least 2 characters.");

        return Ok(await geocodingService.SearchAsync(text.Trim(), ct));
    }

    [HttpGet("search")]
    public async Task<ActionResult<List<PlaceResultDto>>> Search(
        [FromQuery] double lat,
        [FromQuery] double lon,
        [FromQuery] StopCategory category,
        CancellationToken ct,
        [FromQuery] int radius = 1000)
    {
        if (lat is < -90 or > 90)
            throw new BadRequestException("Latitude must be between -90 and 90.");

        if (lon is < -180 or > 180)
            throw new BadRequestException("Longitude must be between -180 and 180.");

        if (radius is < 100 or > 5000)
            throw new BadRequestException("Radius must be between 100 and 5000 meters.");

        return Ok(await placesService.SearchAsync(lat, lon, category, radius, ct));
    }

    [HttpGet("details")]
    public async Task<ActionResult<PlaceDetailsDto>> Details(
        [FromQuery] string name,
        [FromQuery] double lat,
        [FromQuery] double lon,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("Place name is required.");

        if (lat is < -90 or > 90)
            throw new BadRequestException("Latitude must be between -90 and 90.");

        if (lon is < -180 or > 180)
            throw new BadRequestException("Longitude must be between -180 and 180.");

        var details = await placeDetailsService.GetDetailsAsync(name.Trim(), lat, lon, ct)
            ?? throw new NotFoundException("No Wikipedia article found for this place.");

        return Ok(details);
    }

    [HttpGet("find")]
    public async Task<ActionResult<List<FoundPlaceDto>>> Find(
        [FromQuery] string name,
        [FromQuery] double lat,
        [FromQuery] double lon,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length < 2)
            throw new BadRequestException("Place name must be at least 2 characters.");

        if (lat is < -90 or > 90)
            throw new BadRequestException("Latitude must be between -90 and 90.");

        if (lon is < -180 or > 180)
            throw new BadRequestException("Longitude must be between -180 and 180.");

        return Ok(await geocodingService.FindPlaceAsync(name.Trim(), lat, lon, ct));
    }
}