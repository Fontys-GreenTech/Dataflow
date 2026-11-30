namespace Dataflow.Core.Agents;

public sealed class TokenUsageMonitor : ITokenUsageMonitor
{
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens { get; set; }
}
