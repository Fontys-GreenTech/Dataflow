using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Threading.Tasks;
using Dataflow.Core.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using OpenAI.Chat;
using ChatMessageContent = Microsoft.SemanticKernel.ChatMessageContent;
using Shouldly;

namespace Dataflow.Core.Tests.Diagnostics;

#pragma warning disable OPENAI001 // the model factory is the only way to fake a completion
internal sealed class TokenUsageFilterTests
{
    [Test]
    public async Task OneModelReplyWithSeveralToolCallsIsCountedOnce()
    {
        await using var provider = new ServiceCollection().AddMetrics().BuildServiceProvider();
        var metrics = new DataflowMetrics(
            provider.GetRequiredService<IMeterFactory>(),
            Microsoft.Extensions.Options.Options.Create(new LlmPricingOptions()));

        var recorded = new List<(long Value, string? Agent, string? Type)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Name == "dataflow.llm.token.usage")
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
        {
            string? agent = null, type = null;
            foreach (var tag in tags)
            {
                if (tag.Key == "dataflow.agent") agent = (string?)tag.Value;
                if (tag.Key == "gen_ai.token.type") type = (string?)tag.Value;
            }
            recorded.Add((value, agent, type));
        });
        listener.Start();

        var usage = OpenAIChatModelFactory.ChatTokenUsage(outputTokenCount: 20, inputTokenCount: 100, totalTokenCount: 120);
        var reply = new ChatMessageContent(AuthorRole.Assistant, "")
        {
            InnerContent = OpenAIChatModelFactory.ChatCompletion(usage: usage),
        };
        var filter = new TokenUsageFilter(metrics, "Formatting", "fake", "workflow");

        // Two tool calls from the same reply
        foreach (var index in new[] { 0, 1 })
        {
            var function = KernelFunctionFactory.CreateFromMethod(() => "ok");
            var context = new AutoFunctionInvocationContext(new Kernel(), function, new FunctionResult(function), new ChatHistory(), reply)
            {
                FunctionSequenceIndex = index,
            };
            await filter.OnAutoFunctionInvocationAsync(context, _ => Task.CompletedTask);
        }

        recorded.ShouldBe([(100, "Formatting", "input"), (20, "Formatting", "output")]);
    }
}
