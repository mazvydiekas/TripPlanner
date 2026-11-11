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

        // The model doesn't know today's date – without this, "this weekend" becomes a guess
        List<ChatMessage> messages =
        [
            new(ChatRole.System,
                $"Today is {DateOnly.FromDateTime(DateTime.UtcNow):yyyy-MM-dd}. " +
                "Always use the tools for places, weather, routes, place details and prices – never answer these from memory. " +
                "If a tool returns an error, tell the user what failed instead of guessing. " +
                "Do not ask follow-up questions; if a place is ambiguous, pick the best match and mention which one you used."),
            new(ChatRole.User, message)
        ];

        var response = await chatClient.GetResponseAsync(messages, new ChatOptions { Tools = tools.All() }, ct);

        // response.Messages holds the whole exchange, including the tool calls the model made
        var toolCalls = response.Messages
            .SelectMany(m => m.Contents.OfType<FunctionCallContent>())
            .Select(c => $"{c.Name}({string.Join(", ", c.Arguments ?? new Dictionary<string, object?>())})");

        // What each tool returned (or the exception it threw) – shows why the model answered the way it did
        var toolResults = response.Messages
            .SelectMany(m => m.Contents.OfType<FunctionResultContent>())
            .Select(r => r.Exception is not null
                ? $"ERROR: {r.Exception.Message}"
                : r.Result?.ToString());

        return Ok(new
        {
            response.Text,
            Tokens = response.Usage?.TotalTokenCount,
            ToolCalls = toolCalls,
            ToolResults = toolResults
        });
    }
}