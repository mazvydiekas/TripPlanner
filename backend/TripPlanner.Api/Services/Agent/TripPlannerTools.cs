using System.ComponentModel;
using Microsoft.Extensions.AI;
using TripPlanner.Api.DTOs.Places;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.Agent;

// Thin wrappers over the external services; the LLM reads the names and descriptions to decide what to call
public class TripPlannerTools(IGeocodingService geocoding)
{
    [Description("Finds a city or place by name. Returns coordinates and country. " +
                 "Call this first: the other tools need latitude and longitude.")]
    public async Task<List<GeocodeResultDto>> Geocode(
        [Description("City or place name, e.g. 'Porto' or 'Porto, Portugal'")] string text,
        CancellationToken ct)
    {
        var results = await geocoding.SearchAsync(text, ct);
        return results.Take(3).ToList(); // fewer results = fewer tokens
    }

    public IList<AITool> All() =>
    [
        AIFunctionFactory.Create(Geocode, "geocode"),
    ];
}
