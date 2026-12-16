using System;
using System.Threading.Tasks;
using Dataflow.Core.Agents;
using Dataflow.Core.Diagnostics;
using Dataflow.Core.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using NSubstitute;
using Shouldly;

namespace Dataflow.Core.Tests.Agents;

internal sealed class AgentReplyTests
{
    [TestCase("[1]")]
    [TestCase("```json\n[1]\n```")]
    [TestCase("```\r\n[1]\r\n```\n")]
    [TestCase("```json [1]```")]
    public void StripCodeFenceLeavesOnlyTheJson(string reply) =>
        AgentReply.StripCodeFence(reply).ShouldBe("[1]");

    [Test]
    public async Task ComparingNothingDoesNotCallTheModel()
    {
        var chat = Substitute.For<IChatCompletionService>();
        var agent = new ComparisonAgent(
            new Kernel(),
            chat,
            new AgentModelOptions { ModelId = "fake", ApiKey = "fake", Endpoint = "http://fake.invalid", McpServers = [] },
            Microsoft.Extensions.Options.Options.Create(new PromptExecutionOptions { Temperature = 0 }),
            Substitute.For<ITokenUsageMonitor>());

        var result = await agent.CompareAsync(Guid.NewGuid(), []);

        result.Waarnemingen.ShouldBeEmpty();
        result.Samenvoegingen.ShouldBeEmpty();
        chat.ReceivedCalls().ShouldBeEmpty();
    }
}
