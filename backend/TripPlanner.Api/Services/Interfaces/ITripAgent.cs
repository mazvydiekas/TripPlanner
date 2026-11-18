using Microsoft.Extensions.AI;
using TripPlanner.Api.DTOs.Agent;

namespace TripPlanner.Api.Services.Interfaces;

public interface ITripAgent
{
    Task<ChatResponse<AgentPlan>> RunAsync(string userPrompt, CancellationToken ct);
}