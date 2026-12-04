namespace Dataflow.Core.Options;

public sealed record AgentModelOptions
{
    public required string ModelId { get; init; }
    public required string Endpoint { get; init; }
    public required string ApiKey { get; init; }
    public double? Temperature { get; set; }
    public required string[] McpServers { get; set; } = [];
}
