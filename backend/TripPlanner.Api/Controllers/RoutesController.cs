using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Api.DTOs.Routes;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class RoutesController(IRoutingService routingService) : ControllerBase
{
    // POST, not GET: the input is a list of points, which doesn't fit well in a query string
    [HttpPost]
    public async Task<ActionResult<RouteResultDto>> GetRoute(
        [FromBody] RouteRequest request,
        CancellationToken ct)
    {
        return Ok(await routingService.GetRouteAsync(request.Points!, request.Mode!.Value, ct));
    }
}