using Microsoft.Extensions.AI;
using TripPlanner.Api.DTOs.Trips;

namespace TripPlanner.Api.DTOs.Agent;

// Result of one agent run: the validated plan as trip DTOs, plus the whole conversation and token usage (for logging / the test endpoint)
public record AgentRunResult(
    string Message,
    GeneratedTrip? Trip,
    List<ChatMessage> Conversation,
    UsageDetails Usage);