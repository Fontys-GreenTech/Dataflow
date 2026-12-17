using System;
using System.Threading.Tasks;
using Microsoft.SemanticKernel;

namespace Dataflow.Core.Diagnostics;

/// <summary>
/// Records the tokens of the model calls that ask for tool calls. The agent records only the final call
/// of a chat, so without this the calls in between are missing from the metrics.
/// </summary>
public sealed class TokenUsageFilter(DataflowMetrics metrics, string agent, string model, string workflow) : IAutoFunctionInvocationFilter
{
    public async Task OnAutoFunctionInvocationAsync(AutoFunctionInvocationContext context, Func<AutoFunctionInvocationContext, Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        // One model reply can ask for several tool calls and each one runs this filter: count the reply once.
        if (context.FunctionSequenceIndex == 0
            && context.ChatMessageContent.InnerContent is OpenAI.Chat.ChatCompletion completion)
        {
            metrics.RecordTokenUsage(model, agent, workflow,
                completion.Usage.InputTokenCount, completion.Usage.OutputTokenCount);
        }

        await next(context).ConfigureAwait(false);
    }
}
