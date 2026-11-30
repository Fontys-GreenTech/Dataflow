namespace Dataflow.Core.Options;

public sealed record PromptExecutionOptions
{
    public required float Temperature { get; set; }
}
