using System;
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

public sealed class FormattingAgent(
    [FromKeyedServices(AgentNames.Formatting)] Kernel kernel,
    [FromKeyedServices(AgentNames.Formatting)] IChatCompletionService chat,
    [FromKeyedServices(AgentNames.Formatting)] AgentModelOptions agentOptions,
    IOptions<PromptExecutionOptions> options,
    ITokenUsageMonitor tokenUsageMonitor)
{
    private readonly ChatHistory _history = new(
            PromptLoader.Load("FormattingAgent.md")
            .Replace("{{JSON_SCHEMA}}", WaarnemingSchema.Json));
    private readonly OpenAIPromptExecutionSettings _settings = new()
    {
        FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
        Temperature = agentOptions.Temperature ?? options.Value.Temperature
    };

    public async Task<List<Waarneming>> CollectAsync(Coordinaten min, Coordinaten max, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        _history.AddUserMessage($"Verzamel waarnemingen tussen {from} en {to} binnen de volgende coordinaten: [min: {min}, max: {max}]");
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
        var waarnemingen = JsonSerializer.Deserialize<List<Waarneming>>(content);

        if (waarnemingen is null)
        {
            // TODO: Truncate content? Also log instead of exceptions
            throw new AgentOutputException($"Agent response could not be parsed to Waarneming: {content}");
        }

        _history.AddAssistantMessage(content);
        return waarnemingen;
    }
}
