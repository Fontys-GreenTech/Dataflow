using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Agents;
using Dataflow.Core.ApplicationExtensions;
using Dataflow.Core.Diagnostics;
using Dataflow.Core.Options;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using NSubstitute;
using Shouldly;

namespace Dataflow.Core.Tests.Agents;

internal sealed class AgentChatHistoryTests
{
    // What the model received on each call. Copied, because an agent keeps adding to its history afterwards.
    private readonly List<(AuthorRole Role, string Content)[]> _calls = [];

    [SetUp]
    public void SetUp() => _calls.Clear();

    [Test]
    public async Task FormattingAgentsInSeparateScopesDoNotShareHistory()
    {
        await using var provider = CreateProvider(AgentNames.Formatting, "[]");

        await AssertSeparateHistories<FormattingAgent>(provider, (agent, year) =>
            agent.CollectAsync(Guid.NewGuid(), new Coordinaten(4, 51), new Coordinaten(5, 52),
                new DateOnly(year, 1, 1), new DateOnly(year, 2, 1)));
    }

    [Test]
    public async Task ComparisonAgentsInSeparateScopesDoNotShareHistory()
    {
        await using var provider = CreateProvider(AgentNames.Comparison, """{"Waarnemingen":[],"Samenvoegingen":[]}""");

        await AssertSeparateHistories<ComparisonAgent>(provider, (agent, year) =>
            agent.CompareAsync(Guid.NewGuid(), [new Waarneming
            {
                Id = Guid.NewGuid(),
                JobId = Guid.NewGuid(),
                CreatedAt = DateTimeOffset.UtcNow,
                Bron = "GBIF",
                BronId = "1",
                Coordinaten = new Coordinaten(5, 51),
                ObservatieDatum = new DateOnly(year, 1, 1)
            }]));
    }

    private async Task AssertSeparateHistories<TAgent>(ServiceProvider provider, Func<TAgent, int, Task> chat)
        where TAgent : class
    {
        await using var firstScope = provider.CreateAsyncScope();
        await using var secondScope = provider.CreateAsyncScope();
        var first = firstScope.ServiceProvider.GetRequiredService<TAgent>();
        var second = secondScope.ServiceProvider.GetRequiredService<TAgent>();

        await chat(first, 2001);
        await chat(second, 2002);
        await chat(first, 2003);

        // A new chat holds only the system prompt and its own question
        AuthorRole[] newChat = [AuthorRole.System, AuthorRole.User];
        _calls[0].Select(m => m.Role).ShouldBe(newChat);
        _calls[1].Select(m => m.Role).ShouldBe(newChat);
        _calls[1][1].Content.ShouldContain("2002");
        _calls[1][1].Content.ShouldNotContain("2001");

        // The first chat remembers its own turns, and nothing from the second
        _calls[2].Select(m => m.Role).ShouldBe([.. newChat, AuthorRole.Assistant, AuthorRole.User]);
        _calls[2].ShouldNotContain(m => m.Content.Contains("2002"));
    }

    /// <summary>The real agent registrations, with the model of one agent replaced by a fake.</summary>
    private ServiceProvider CreateProvider(string agentName, string reply)
    {
        var settings = new Dictionary<string, string?>();
        foreach (var name in new[] { AgentNames.Formatting, AgentNames.Comparison })
        {
            settings[$"AgentOptions:Agents:{name}:ModelId"] = "fake";
            settings[$"AgentOptions:Agents:{name}:ApiKey"] = "fake";
            settings[$"AgentOptions:Agents:{name}:Endpoint"] = "http://fake.invalid";
        }

        var chat = Substitute.For<IChatCompletionService>();
        chat.GetChatMessageContentsAsync(Arg.Any<ChatHistory>(), Arg.Any<PromptExecutionSettings>(), Arg.Any<Kernel>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _calls.Add(call.Arg<ChatHistory>().Select(m => (m.Role, m.Content!)).ToArray());
                return Task.FromResult<IReadOnlyList<ChatMessageContent>>([new ChatMessageContent(AuthorRole.Assistant, reply)]);
            });

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddMetrics();
        services.AddSingleton<DataflowMetrics>();
        services.AddAgents(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.AddKeyedSingleton(agentName, chat); // registered last, so it wins over the OpenAI client

        return services.BuildServiceProvider(validateScopes: true);
    }
}
