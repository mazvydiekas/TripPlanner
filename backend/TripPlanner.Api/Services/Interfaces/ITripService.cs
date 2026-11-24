using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.DTOs.Agent;

namespace TripPlanner.Api.Services.Interfaces;

public interface ITripService
{
    Task<List<TripSummaryDto>> GetMyTripsAsync(Guid userId);
    Task<TripDto> GetByIdAsync(int tripId, Guid userId);
    Task<TripDto> CreateAsync(CreateTripRequest request, Guid userId);
    Task<TripDto> CreateFromPlanAsync(GeneratedTrip plan, string originalPrompt, Guid userId);
    Task<TripDto> ReplaceFromPlanAsync(int tripId, GeneratedTrip plan, Guid userId);
    Task<TripDto> UpdateAsync(int tripId, UpdateTripRequest request, Guid userId);
    Task DeleteAsync(int tripId, Guid userId);
}