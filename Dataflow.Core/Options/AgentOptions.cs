using System.Collections.Generic;

namespace Dataflow.Core.Options;

public sealed record AgentOptions
{
    public Dictionary<string, AgentModelOptions> Agents { get; set; } = new();
}
