using System;
using System.Linq;
using System.Threading.Tasks;
using Dataflow.Core.Agents;
using Dataflow.Core.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Dataflow.Core.Tests.Agents;

internal sealed class McpToolProviderTests
{
    [Test]
    public async Task UnavailableServerThrowsInsteadOfBeingSkipped()
    {
        await using var provider = new McpToolProvider(
            Microsoft.Extensions.Options.Options.Create(new McpOptions()),
            NullLoggerFactory.Instance,
            NullLogger<McpToolProvider>.Instance);

        Should.Throw<InvalidOperationException>(() => provider.GetPlugins(["NDFF"]).ToList())
            .Message.ShouldContain("NDFF");
    }
}
