using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using TripPlanner.Api.Exceptions;

namespace TripPlanner.Api.Controllers;

// Temporary: checks that the LLM connection works. Remove once /api/trips/generate exists.
[ApiController]
[Authorize]
[Route("api/llm")]
public class LlmTestController(IChatClient chatClient) : ControllerBase
{
    [HttpGet("ping")]
    public async Task<IActionResult> Ping([FromQuery] string message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new BadRequestException("Message is required.");

        var response = await chatClient.GetResponseAsync(message, cancellationToken: ct);

        return Ok(new { response.Text, Tokens = response.Usage?.TotalTokenCount });
    }
}