using TripPlanner.Api.DTOs.Places;

namespace TripPlanner.Api.Services.Interfaces;

public interface IGeocodingService
{
    Task<List<GeocodeResultDto>> SearchAsync(string text, CancellationToken ct = default);
}