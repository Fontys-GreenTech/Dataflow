using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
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
    private static readonly Lazy<string> Prompt = new(() =>
        PromptLoader.Load("ComparisonAgent.md")
        .Replace("{{JSON_SCHEMA}}", WaarnemingSchema.Json));

    private readonly ChatHistory _history = new(Prompt.Value);
    private readonly OpenAIPromptExecutionSettings _settings = new()
    {
        FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
        Temperature = agentOptions.Temperature ?? options.Value.Temperature
    };

    public async Task<MergeResult> CompareAsync(Guid jobId, IReadOnlyCollection<Waarneming> waarnemingen, CancellationToken ct = default)
    {
        if (waarnemingen.Count == 0)
            return new MergeResult { Waarnemingen = [], Samenvoegingen = [] };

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
        // The prompt asks for one object: { "Waarnemingen": [...], "Samenvoegingen": [...] }
        MergeResult? mergeResult = null;
        if (JsonNode.Parse(AgentReply.StripCodeFence(content)) is JsonObject root)
        {
            // The internal fields aren't in the agent's schema: keep an Id the agent passed through, else stamp new ones
            var createdAt = DateTimeOffset.UtcNow;
            if (root["Waarnemingen"] is JsonArray items)
                foreach (var item in items.OfType<JsonObject>())
                {
                    if (!Guid.TryParse(item["Id"]?.ToString(), out _))
                        item["Id"] = Guid.NewGuid();
                    item["JobId"] = jobId;
                    item["CreatedAt"] ??= createdAt;
                }
            mergeResult = root.Deserialize<MergeResult>();
        }

        if (mergeResult is null)
        {
            // TODO: Truncate content? Also log instead of exceptions
            throw new AgentOutputException($"Agent response could not be parsed to MergeResult: {content}");
        }

        _history.AddAssistantMessage(content);
        return mergeResult;
    }
}
