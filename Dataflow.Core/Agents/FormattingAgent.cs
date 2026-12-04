using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Options;
using Dataflow.Core.Prompts;
using Dataflow.ResultStore;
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

    public async Task<string> SendAsync(string userInput, CancellationToken ct = default)
    {
        _history.AddUserMessage(userInput);
        var result = await chat.GetChatMessageContentAsync(_history, _settings, kernel, ct);

        if (result.InnerContent is OpenAI.Chat.ChatCompletion innerContent)
        {
            tokenUsageMonitor.InputTokens = innerContent.Usage.InputTokenCount;
            tokenUsageMonitor.OutputTokens = innerContent.Usage.OutputTokenCount;
            tokenUsageMonitor.TotalTokens = innerContent.Usage.TotalTokenCount;
        }

        _history.AddAssistantMessage(result.Content ?? string.Empty);
        return result.Content ?? string.Empty;
    }
}
