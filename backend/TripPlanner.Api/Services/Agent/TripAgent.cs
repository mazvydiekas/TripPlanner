using System.Diagnostics;
using Microsoft.Extensions.AI;
using TripPlanner.Api.DTOs.Agent;
using TripPlanner.Api.DTOs.Trips;
using TripPlanner.Api.Exceptions;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.Agent;

// Runs one agent request: system prompt + user prompt + tools → LLM → validated plan.
// The tool loop itself (call tool → send result back → repeat, max 10 rounds)
// is done by UseFunctionInvocation, configured in Program.cs.
public class TripAgent(IChatClient chatClient, TripPlannerTools tools, ILogger<TripAgent> logger) : ITripAgent
{
    // How many times the LLM may fix an invalid plan. Each fix resends the whole conversation (~10–15k tokens).
    private const int MaxCorrections = 1;

    public Task<AgentRunResult> RunAsync(string userPrompt, Func<string, Task>? onProgress, CancellationToken ct) =>
        RunCoreAsync(userPrompt, userPrompt, onProgress, ct);

    // Same loop, with the saved trip as context. The agent returns the whole updated plan (or none).
    public Task<AgentRunResult> ReplanAsync(TripDto trip, string request, Func<string, Task>? onProgress, CancellationToken ct) =>
        RunCoreAsync(
            AgentPrompts.Replan(AgentPlanConverter.FromTrip(trip), request),
            $"[replan trip {trip.Id}] {request}",
            onProgress, ct);

    // userMessage: what the LLM gets; logLabel: what the log shows (a replan message holds the whole trip JSON)
    private async Task<AgentRunResult> RunCoreAsync(
        string userMessage, string logLabel, Func<string, Task>? onProgress, CancellationToken ct)
    {
        onProgress ??= _ => Task.CompletedTask;   // so the code below never checks for null

        List<ChatMessage> messages =
        [
            new(ChatRole.System, AgentPrompts.System()),
            new(ChatRole.User, userMessage)
        ];
        var options = new ChatOptions { Tools = WithProgress(tools.All(), onProgress) };
        var usage = new UsageDetails();
        var stopwatch = Stopwatch.StartNew();

        await onProgress(AgentProgressMessages.Started);

        for (var attempt = 0; ; attempt++)
        {
            // <AgentPlan>: sends a JSON schema of AgentPlan as the response format; the tool loop still runs first
            var response = await chatClient.GetResponseAsync<AgentPlan>(messages, options, cancellationToken: ct);
            messages.AddMessages(response);   // keep tool calls/results, so a correction doesn't need to call tools again
            if (response.Usage is not null)
                usage.Add(response.Usage);

            await onProgress(AgentProgressMessages.Checking);

            // TryGetResult: false if the JSON doesn't match AgentPlan (instead of throwing like .Result)
            List<string> errors = response.TryGetResult(out var plan)
                ? AgentPlanConverter.Validate(plan)
                : ["The answer is not valid JSON in the required format."];

            if (errors.Count == 0)
            {
                LogRun(logLabel, messages, usage, stopwatch.Elapsed);
                return new AgentRunResult(plan!.Message, AgentPlanConverter.ToTrip(plan), messages, usage);
            }

            logger.LogWarning("Agent plan rejected (attempt {Attempt}): {Errors}", attempt + 1, string.Join(" | ", errors));

            if (attempt == MaxCorrections)
            {
                LogRun(logLabel, messages, usage, stopwatch.Elapsed);
                throw new AgentOutputException("The AI could not produce a valid plan. Try rephrasing the request.");
            }

            // Send the problems back and let the LLM fix its own answer
            await onProgress(AgentProgressMessages.Fixing);
            messages.Add(new ChatMessage(ChatRole.User,
                "Your plan has these problems:\n- " + string.Join("\n- ", errors) +
                "\nReturn the corrected plan in the same JSON format. Call tools again only if you need new data."));
        }
    }

    // Every tool gets the progress wrapper; the model sees the same tools as before
    private static List<AITool> WithProgress(IList<AITool> all, Func<string, Task> onProgress) =>
        all.Select(t => t is AIFunction f ? new ProgressAIFunction(f, onProgress) : t).ToList();

    // One line per tool call + a summary line, so a run can be followed in the console
    private void LogRun(string userPrompt, List<ChatMessage> messages, UsageDetails usage, TimeSpan elapsed)
    {
        var calls = messages.SelectMany(m => m.Contents.OfType<FunctionCallContent>());
        var results = messages.SelectMany(m => m.Contents.OfType<FunctionResultContent>());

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
        var rounds = messages.Count(m => m.Role == ChatRole.Assistant);

        logger.LogInformation(
            "Agent run finished in {Seconds:F1}s: {Rounds} LLM rounds, {Tokens} tokens (input {Input}, output {Output}). Prompt: {Prompt}",
            elapsed.TotalSeconds, rounds, usage.TotalTokenCount, usage.InputTokenCount, usage.OutputTokenCount, userPrompt);
    }
}
