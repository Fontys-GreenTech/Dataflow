namespace Dataflow.Core.Options;

public sealed record AgentOptions
{
    public required string ModelId { get; init; }
    public required string Endpoint { get; init; }
    public required string ApiKey { get; init; }
}
