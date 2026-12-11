namespace Dataflow.Core.Agents;

public interface ITokenUsageMonitor
{
    // TODO: Separate token usage monitors for both agents, also expose these as metrics
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens { get; set; }
}
