using TripPlanner.Api.DTOs.Places;

namespace TripPlanner.Api.Services.Interfaces;

public interface IGeocodingService
{
    Task<List<GeocodeResultDto>> SearchAsync(string text, CancellationToken ct = default);
    Task<List<FoundPlaceDto>> FindPlaceAsync(string name, double nearLat, double nearLon, CancellationToken ct = default);
}