namespace TripPlanner.Api.DTOs.Trips;

// Message: the agent's text (summary, refusal, "place not found"...).
// Trip: the saved trip, or null when the agent didn't produce a plan.
// (for a replan: null = the trip was not changed).
public record GenerateTripResponse(string Message, TripDto? Trip);