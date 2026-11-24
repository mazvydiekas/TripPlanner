using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.Models;

namespace TripPlanner.Api.Repositories.Interfaces;

public interface ITripRepository
{
    Task<List<TripSummaryDto>> GetSummariesAsync(Guid userId);
    Task<Trip?> GetAsync(int tripId, Guid userId);
    Task<Trip?> GetWithDetailsAsync(int tripId, Guid userId);
    Task AddAsync(Trip trip);
    void Remove(Trip trip);
    Task SaveChangesAsync();
    void RemoveStops(IEnumerable<Stop> stops);
    void RemoveDays(IEnumerable<Day> days);
}