using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Agent;

namespace TripPlanner.Api.Controllers;

// Temporary: checks that the LLM connection works. Remove once /api/trips/generate exists.
[ApiController]
[Authorize]
[Route("api/llm")]
public class LlmTestController(IChatClient chatClient, TripPlannerTools tools) : ControllerBase
{
    [HttpGet("ping")]
    public async Task<IActionResult> Ping([FromQuery] string message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new BadRequestException("Message is required.");

        var response = await chatClient.GetResponseAsync(message, cancellationToken: ct);

        return Ok(new { response.Text, Tokens = response.Usage?.TotalTokenCount });
    }

    [HttpGet("tools")]
    public async Task<IActionResult> Tools([FromQuery] string message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new BadRequestException("Message is required.");

        var response = await chatClient.GetResponseAsync(message, new ChatOptions { Tools = tools.All() }, ct);

        // response.Messages holds the whole exchange, including the tool calls the model made
        var toolCalls = response.Messages
            .SelectMany(m => m.Contents.OfType<FunctionCallContent>())
            .Select(c => $"{c.Name}({string.Join(", ", c.Arguments ?? new Dictionary<string, object?>())})");

        return Ok(new { response.Text, Tokens = response.Usage?.TotalTokenCount, ToolCalls = toolCalls });
    }
}