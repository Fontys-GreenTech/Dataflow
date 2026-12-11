using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Diagnostics;
using Dataflow.Core.Exceptions;
using Dataflow.Core.Options;
using Dataflow.Core.Prompts;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace Dataflow.Core.Agents;

public sealed class ComparisonAgent(
    [FromKeyedServices(AgentNames.Comparison)] Kernel kernel,
    [FromKeyedServices(AgentNames.Comparison)] IChatCompletionService chat,
    [FromKeyedServices(AgentNames.Comparison)] AgentModelOptions agentOptions,
    IOptions<PromptExecutionOptions> options,
    ITokenUsageMonitor tokenUsageMonitor)
{
    private readonly ChatHistory _history = new(
        PromptLoader.Load("ComparisonAgent.md")
        .Replace("{{JSON_SCHEMA}}", WaarnemingSchema.Json));
    private readonly OpenAIPromptExecutionSettings _settings = new()
    {
        FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
        Temperature = agentOptions.Temperature ?? options.Value.Temperature
    };

    public async Task<List<MergeResult>> CompareAsync(IReadOnlyCollection<Waarneming> waarnemingen, CancellationToken ct = default)
    {
        var waarnemingenJson = JsonSerializer.Serialize(waarnemingen);
        _history.AddUserMessage(waarnemingenJson);

        var result = await chat.GetChatMessageContentAsync(_history, _settings, kernel, ct);

        if (result.InnerContent is OpenAI.Chat.ChatCompletion innerContent)
        {
            tokenUsageMonitor.InputTokens = innerContent.Usage.InputTokenCount;
            tokenUsageMonitor.OutputTokens = innerContent.Usage.OutputTokenCount;
            tokenUsageMonitor.TotalTokens = innerContent.Usage.TotalTokenCount;
        }

        var content = result.Content;
        if (content is null)
        {
            throw new AgentOutputException("Agent response was empty.");
        }
        var mergeResults = JsonSerializer.Deserialize<List<MergeResult>>(content);

        if (mergeResults is null)
        {
            // TODO: Truncate content? Also log instead of exceptions
            throw new AgentOutputException($"Agent response could not be parsed to Waarneming: {content}");
        }

        _history.AddAssistantMessage(content);
        return mergeResults;
    }
}
