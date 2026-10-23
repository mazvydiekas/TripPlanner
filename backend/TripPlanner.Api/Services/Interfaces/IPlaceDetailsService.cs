using TripPlanner.Api.DTOs.Places;

namespace TripPlanner.Api.Services.Interfaces;

public interface IPlaceDetailsService
{
    Task<PlaceDetailsDto?> GetDetailsAsync(string name, double lat, double lon, CancellationToken ct = default);
}