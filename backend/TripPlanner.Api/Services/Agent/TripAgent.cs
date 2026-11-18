using System.Diagnostics;
using Microsoft.Extensions.AI;
using TripPlanner.Api.Services.Interfaces;
using TripPlanner.Api.DTOs.Agent;

namespace TripPlanner.Api.Services.Agent;

// Runs one agent request: system prompt + user prompt + tools → LLM.
// The tool loop itself (call tool → send result back → repeat, max 10 rounds)
// is done by UseFunctionInvocation, configured in Program.cs.
public class TripAgent(IChatClient chatClient, TripPlannerTools tools, ILogger<TripAgent> logger) : ITripAgent
{
    public async Task<ChatResponse<AgentPlan>> RunAsync(string userPrompt, CancellationToken ct)
        {
            List<ChatMessage> messages =
            [
                new(ChatRole.System, AgentPrompts.System()),
                new(ChatRole.User, userPrompt)
            ];

            var stopwatch = Stopwatch.StartNew();
            // <AgentPlan>: sends a JSON schema of AgentPlan as the response format; the tool loop still runs first
            var response = await chatClient.GetResponseAsync<AgentPlan>(messages, new ChatOptions { Tools = tools.All() }, cancellationToken: ct);
            stopwatch.Stop();

            LogRun(userPrompt, response, stopwatch.Elapsed);
            return response;
        }

    // One line per tool call + a summary line, so a run can be followed in the console
    private void LogRun(string userPrompt, ChatResponse response, TimeSpan elapsed)
    {
        var calls = response.Messages.SelectMany(m => m.Contents.OfType<FunctionCallContent>());
        var results = response.Messages.SelectMany(m => m.Contents.OfType<FunctionResultContent>());

        // The function-invocation loop adds results in the same order as the calls
        foreach (var (call, result) in calls.Zip(results))
        {
            var args = string.Join(", ", call.Arguments?.Select(a => $"{a.Key}={a.Value}") ?? []);

            if (result.Exception is not null)
                logger.LogWarning("Tool {Tool}({Args}) failed: {Error}", call.Name, args, result.Exception.Message);
            else
                logger.LogInformation("Tool {Tool}({Args}) -> {Chars} chars",
                    call.Name, args, result.Result?.ToString()?.Length ?? 0);
        }

        // Every assistant message is one LLM request (each tool round costs one request of the daily quota)
        var rounds = response.Messages.Count(m => m.Role == ChatRole.Assistant);

        logger.LogInformation(
            "Agent run finished in {Seconds:F1}s: {Rounds} LLM rounds, {Tokens} tokens (input {Input}, output {Output}). Prompt: {Prompt}",
            elapsed.TotalSeconds, rounds,
            response.Usage?.TotalTokenCount, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount,
            userPrompt);
    }
}