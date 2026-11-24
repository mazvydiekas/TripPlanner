using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Agent;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TripsController(
    ITripService tripService,
    ITripAgent agent,
    IOptions<JsonOptions> jsonOptions,
    ILogger<TripsController> logger) : ControllerBase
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
        var response = await GenerateAndSaveAsync(request.Prompt, NoProgress, ct);

        // No plan (off-topic request, place not found, past dates...) → nothing is saved
        return response.Trip is null
            ? Ok(response)
            : CreatedAtAction(nameof(GetById), new { id = response.Trip.Id }, response);
    }

    // Same as Generate, but streams progress as Server-Sent Events while the agent works.
    // Model validation (400) has already run here, before anything is streamed.
    [HttpPost("generate/stream")]
    public Task GenerateStream(GenerateTripRequest request, CancellationToken ct) =>
        StreamAsync(onProgress => GenerateAndSaveAsync(request.Prompt, onProgress, ct), ct);

    // Runs the agent with the existing trip as context and replaces its days and stops with the new plan.
    // No plan (off-topic, different city...) → the trip stays unchanged and Trip is null.
    [HttpPost("{id:int}/replan")]
    public async Task<ActionResult<GenerateTripResponse>> Replan(int id, ReplanTripRequest request, CancellationToken ct)
    {
        var current = await GetReplannableTripAsync(id);
        return Ok(await ReplanAndSaveAsync(current, request.Prompt, NoProgress, ct));
    }

    // Same as Replan, streamed like GenerateStream
    [HttpPost("{id:int}/replan/stream")]
    public async Task ReplanStream(int id, ReplanTripRequest request, CancellationToken ct)
    {
        var current = await GetReplannableTripAsync(id);   // 404 / 400 as normal responses, before the stream starts
        await StreamAsync(onProgress => ReplanAndSaveAsync(current, request.Prompt, onProgress, ct), ct);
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

    // Agent run + save for a new trip; used by Generate and GenerateStream
    private async Task<GenerateTripResponse> GenerateAndSaveAsync(string prompt, Func<string, Task> onProgress, CancellationToken ct)
    {
        var result = await agent.RunAsync(prompt, onProgress, ct);
        if (result.Trip is null)
            return new GenerateTripResponse(result.Message, null);

        await onProgress(AgentProgressMessages.Saving);
        var trip = await tripService.CreateFromPlanAsync(result.Trip, prompt, GetUserId());
        return new GenerateTripResponse(result.Message, trip);
    }

    // Agent run + save for an existing trip; used by Replan and ReplanStream.
    // The caller has already loaded the trip and checked it (404 / 400 before any LLM call).
    private async Task<GenerateTripResponse> ReplanAndSaveAsync(TripDto current, string prompt, Func<string, Task> onProgress, CancellationToken ct)
    {
        var result = await agent.ReplanAsync(current, prompt, onProgress, ct);
        if (result.Trip is null)
            return new GenerateTripResponse(result.Message, null);   // trip stays unchanged

        await onProgress(AgentProgressMessages.Saving);
        var trip = await tripService.ReplaceFromPlanAsync(current.Id, result.Trip, GetUserId());
        return new GenerateTripResponse(result.Message, trip);
    }

    // For the endpoints without streaming
    private static readonly Func<string, Task> NoProgress = _ => Task.CompletedTask;

    // Streams an agent run as Server-Sent Events: "progress" { message } (many),
    // then one "result" (GenerateTripResponse) or one "error" (ProblemDetails).
    private async Task StreamAsync(Func<Func<string, Task>, Task<GenerateTripResponse>> run, CancellationToken ct)
    {
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";   // tells proxies (nginx) not to buffer the stream

        try
        {
            var response = await run(message => WriteEventAsync("progress", new { message }, ct));
            await WriteEventAsync("result", response, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The client closed the connection; nothing left to send
        }
        catch (Exception ex)
        {
            // Status 200 is already sent, so the error goes into the stream as an event
            var problem = GlobalExceptionHandler.ToProblemDetails(ex);
            if (problem.Status >= StatusCodes.Status500InternalServerError)
                logger.LogError(ex, "Agent run failed");

            await WriteEventAsync("error", problem, ct);
        }
    }

    // One SSE event: "event: <name>\ndata: <json>\n\n", flushed so the client gets it right away
    private async Task WriteEventAsync(string eventName, object data, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(data, jsonOptions.Value.JsonSerializerOptions);
        await Response.WriteAsync($"event: {eventName}\ndata: {json}\n\n", ct);
        await Response.Body.FlushAsync(ct);
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Loads the trip (404) and refuses trips that already started (400): the agent may only
    // plan future dates (AgentPlanConverter.Validate), so this saves a failing LLM call.
    private async Task<TripDto> GetReplannableTripAsync(int id)
    {
        var trip = await tripService.GetByIdAsync(id, GetUserId());
        if (trip.StartDate < DateOnly.FromDateTime(DateTime.UtcNow))
            throw new BadRequestException("This trip has already started, so it can't be replanned.");
        return trip;
    }
}