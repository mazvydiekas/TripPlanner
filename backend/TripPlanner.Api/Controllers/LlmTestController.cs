using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Agent;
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

        var response = await agent.RunAsync(message, ct);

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

        var plan = response.Result;
        var errors = AgentPlanConverter.Validate(plan);

        return Ok(new
        {
            plan.Message,
            Errors = errors,
            Days = errors.Count == 0 ? AgentPlanConverter.ToDays(plan) : null,
            Tokens = response.Usage?.TotalTokenCount,
            ToolCalls = toolCalls,
            ToolResults = toolResults
        });
    }
}