using Microsoft.Extensions.AI;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Services.Agent;

// Runs one agent request: system prompt + user prompt + tools → LLM.
// The tool loop itself (call tool → send result back → repeat, max 10 rounds)
// is done by UseFunctionInvocation, configured in Program.cs.
public class TripAgent(IChatClient chatClient, TripPlannerTools tools) : ITripAgent
{
    public async Task<ChatResponse> RunAsync(string userPrompt, CancellationToken ct)
    {
        List<ChatMessage> messages =
        [
            new(ChatRole.System, AgentPrompts.System()),
            new(ChatRole.User, userPrompt)
        ];

        return await chatClient.GetResponseAsync(messages, new ChatOptions { Tools = tools.All() }, ct);
    }
}