using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TripsController(ITripService tripService, ITripAgent agent) : ControllerBase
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

        // Runs the AI agent on the prompt and saves the plan as a new trip.
    // The LLM only returns JSON; saving happens here, in the backend.
    [HttpPost("generate")]
    public async Task<ActionResult<GenerateTripResponse>> Generate(GenerateTripRequest request, CancellationToken ct)
    {
        var result = await agent.RunAsync(request.Prompt, null, ct);

        // No plan (off-topic request, place not found, past dates...) → nothing is saved
        if (result.Trip is null)
            return Ok(new GenerateTripResponse(result.Message, null));

        var trip = await tripService.CreateFromPlanAsync(result.Trip, request.Prompt, GetUserId());
        return CreatedAtAction(nameof(GetById), new { id = trip.Id },
            new GenerateTripResponse(result.Message, trip));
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