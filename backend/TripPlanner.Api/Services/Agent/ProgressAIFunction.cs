using Microsoft.Extensions.AI;

namespace TripPlanner.Api.Services.Agent;

// Wraps a tool: reports a short progress message, then runs the real tool.
// DelegatingAIFunction passes name, description and schema through, so the model sees no difference.
// Tools run one at a time (AllowConcurrentInvocation is false by default), so callbacks never overlap.
public sealed class ProgressAIFunction(AIFunction inner, Func<string, Task> onProgress)
    : DelegatingAIFunction(inner)
{
    protected override async ValueTask<object?> InvokeCoreAsync(
        AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        await onProgress(AgentProgressMessages.ForTool(Name, arguments));
        return await base.InvokeCoreAsync(arguments, cancellationToken);
    }
}