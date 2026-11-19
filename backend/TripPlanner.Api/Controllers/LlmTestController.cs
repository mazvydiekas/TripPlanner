using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

// Temporary: checks that the LLM connection works. Remove once /api/trips/generate exists.
[ApiController]
[Authorize]
[Route("api/llm")]
public class LlmTestController(IChatClient chatClient, ITripAgent agent) : ControllerBase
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

        var progress = new List<string>();
        var result = await agent.RunAsync(message, p => { progress.Add(p); return Task.CompletedTask; }, ct);

        // The whole exchange, including the tool calls the model made
        var toolCalls = result.Conversation
            .SelectMany(m => m.Contents.OfType<FunctionCallContent>())
            .Select(c => $"{c.Name}({string.Join(", ", c.Arguments ?? new Dictionary<string, object?>())})");

        // What each tool returned (or the exception it threw) – shows why the model answered the way it did
        var toolResults = result.Conversation
            .SelectMany(m => m.Contents.OfType<FunctionResultContent>())
            .Select(r => r.Exception is not null
                ? $"ERROR: {r.Exception.Message}"
                : r.Result?.ToString());

        return Ok(new
        {
            result.Message,
            result.Trip,
            Progress = progress,
            Tokens = result.Usage.TotalTokenCount,
            ToolCalls = toolCalls,
            ToolResults = toolResults
        });
    }
}