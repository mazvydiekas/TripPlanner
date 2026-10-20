using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TripsController(ITripService tripService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TripSummaryDto>>> GetMyTrips() =>
        Ok(await tripService.GetMyTripsAsync(GetUserId()));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TripDto>> GetById(int id) =>
        Ok(await tripService.GetByIdAsync(id, GetUserId()));

    [HttpPost]
    public async Task<ActionResult<TripDto>> Create(CreateTripRequest request)
    {
        var trip = await tripService.CreateAsync(request, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = trip.Id }, trip);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TripDto>> Update(int id, UpdateTripRequest request) =>
        Ok(await tripService.UpdateAsync(id, request, GetUserId()));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await tripService.DeleteAsync(id, GetUserId());
        return NoContent();
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}