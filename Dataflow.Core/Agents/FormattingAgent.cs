using System;
using System.Collections.Generic;
using System.Globalization;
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

public sealed class FormattingAgent(
    [FromKeyedServices(AgentNames.Formatting)] Kernel kernel,
    [FromKeyedServices(AgentNames.Formatting)] IChatCompletionService chat,
    [FromKeyedServices(AgentNames.Formatting)] AgentModelOptions agentOptions,
    IOptions<PromptExecutionOptions> options,
    ITokenUsageMonitor tokenUsageMonitor)
{
    private static readonly Lazy<string> Prompt = new(() =>
        PromptLoader.Load("FormattingAgent.md")
        .Replace("{{JSON_SCHEMA}}", WaarnemingSchema.Json));

    private readonly ChatHistory _history = new(Prompt.Value);
    private readonly OpenAIPromptExecutionSettings _settings = new()
    {
        FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
        Temperature = agentOptions.Temperature ?? options.Value.Temperature
    };

    public async Task<List<Waarneming>> CollectAsync(Guid jobId, Coordinaten min, Coordinaten max, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var inv = CultureInfo.InvariantCulture;
        var bbox = string.Join(',',
            min.Lengtegraad.ToString(inv), min.Breedtegraad.ToString(inv),
            max.Lengtegraad.ToString(inv), max.Breedtegraad.ToString(inv));
        _history.AddUserMessage(
            $"""
            Verzamel waarnemingen van {from.ToString("yyyy-MM-dd", inv)} tot en met {to.ToString("yyyy-MM-dd", inv)} binnen bbox {bbox} (minLon,minLat,maxLon,maxLat, WGS84).
            Roep eerst ndff_search_observations aan met bbox="{bbox}", start="{from.ToString("yyyy-MM-dd", inv)}" en end="{to.ToString("yyyy-MM-dd", inv)}", en zet de resultaten om naar het schema.
            """);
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
        // The agent doesn't know the internal fields (they're left out of its schema), so stamp them here
        List<Waarneming>? waarnemingen = null;
        if (JsonNode.Parse(AgentReply.StripCodeFence(content)) is JsonArray items)
        {
            var createdAt = DateTimeOffset.UtcNow;
            foreach (var item in items.OfType<JsonObject>())
            {
                item["Id"] = Guid.NewGuid();
                item["JobId"] = jobId;
                item["CreatedAt"] = createdAt;
            }
            waarnemingen = items.Deserialize<List<Waarneming>>();
        }

        if (waarnemingen is null)
        {
            // TODO: Truncate content? Also log instead of exceptions
            throw new AgentOutputException($"Agent response could not be parsed to Waarneming: {content}");
        }

        _history.AddAssistantMessage(content);
        return waarnemingen;
    }
}
