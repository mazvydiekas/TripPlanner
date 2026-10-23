using TripPlanner.Api.Models;
using TripPlanner.Api.DTOs.Places;

namespace TripPlanner.Api.Services.Interfaces;

public interface IPlacesService
{
    Task<List<PlaceResultDto>> SearchAsync(
    double lat, double lon, StopCategory category, int radiusMeters, CancellationToken ct = default);
}