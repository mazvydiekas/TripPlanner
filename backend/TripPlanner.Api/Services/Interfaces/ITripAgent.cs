using TripPlanner.Api.DTOs.Agent;

namespace TripPlanner.Api.Services.Interfaces;

public interface ITripAgent
{
    Task<AgentRunResult> RunAsync(string userPrompt, CancellationToken ct);
}