using TripPlanner.Api.DTOs.Agent;

namespace TripPlanner.Api.Services.Interfaces;

public interface ITripAgent
{
    // onProgress: called with short status texts while the agent works (null = no progress)
    Task<AgentRunResult> RunAsync(string userPrompt, Func<string, Task>? onProgress, CancellationToken ct);
}