using Microsoft.EntityFrameworkCore;
using TripPlanner.Api.Data.Contexts;
using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.Models;
using TripPlanner.Api.Repositories.Interfaces;

namespace TripPlanner.Api.Repositories;

public class TripRepository(ApplicationDbContext db) : ITripRepository
{

    public Task<List<TripSummaryDto>> GetSummariesAsync(Guid userId) =>
        db.Trips
           .AsNoTracking()
           .Where(t => t.UserId == userId)
           .OrderByDescending(t => t.CreatedAt)
           .Select(t => t.ToSummaryDto())
           .ToListAsync();

    public Task<Trip?> GetAsync(int tripId, Guid userId) =>
        db.Trips.FirstOrDefaultAsync(t => t.Id == tripId && t.UserId == userId);

    public Task<Trip?> GetWithDetailsAsync(int tripId, Guid userId) =>
        db.Trips
           .Include(t => t.Days)
               .ThenInclude(d => d.Stops)
           .AsSplitQuery()
           .FirstOrDefaultAsync(t => t.Id == tripId && t.UserId == userId);

    public Task AddAsync(Trip trip) => db.Trips.AddAsync(trip).AsTask();

    public void Remove(Trip trip) =>
        db.Trips.Remove(trip);

    public Task SaveChangesAsync() =>
        db.SaveChangesAsync();

    public void RemoveStops(IEnumerable<Stop> stops) =>
        db.Stops.RemoveRange(stops);

    public void RemoveDays(IEnumerable<Day> days) =>
        db.Days.RemoveRange(days);
}