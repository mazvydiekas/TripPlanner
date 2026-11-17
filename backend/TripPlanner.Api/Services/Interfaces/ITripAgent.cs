using Microsoft.Extensions.AI;

namespace TripPlanner.Api.Services.Interfaces;

public interface ITripAgent
{
    Task<ChatResponse> RunAsync(string userPrompt, CancellationToken ct);
}