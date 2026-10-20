using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.Models;

namespace TripPlanner.Api.Repositories.Interfaces;

public interface ITripRepository
{
    Task<List<TripSummaryDto>> GetSummariesAsync(int userId);
    Task<Trip?> GetWithDetailsAsync(int tripId, int userId);
    Task AddAsync(Trip trip);
    void Remove(Trip trip);
    Task SaveChangesAsync();
}