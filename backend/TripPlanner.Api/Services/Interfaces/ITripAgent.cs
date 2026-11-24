using TripPlanner.Api.DTOs.Agent;
using TripPlanner.Api.DTOs.Trips;

namespace TripPlanner.Api.Services.Interfaces;

public interface ITripAgent
{
    // onProgress: called with short status texts while the agent works (null = no progress)
    Task<AgentRunResult> RunAsync(string userPrompt, Func<string, Task>? onProgress, CancellationToken ct);

    // Changes an existing trip; the result's Trip is the whole new plan, or null if nothing should change
    Task<AgentRunResult> ReplanAsync(TripDto trip, string request, Func<string, Task>? onProgress, CancellationToken ct);
}