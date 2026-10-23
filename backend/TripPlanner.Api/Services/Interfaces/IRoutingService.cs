using TripPlanner.Api.DTOs.Routes;
using TripPlanner.Api.Models.Preferences;

namespace TripPlanner.Api.Services.Interfaces;

public interface IRoutingService
{
    Task<RouteResultDto> GetRouteAsync(IReadOnlyList<RoutePointDto> points, TravelMode mode, CancellationToken ct = default);
}