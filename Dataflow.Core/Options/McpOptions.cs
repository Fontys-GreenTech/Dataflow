using System.Collections.Generic;

namespace Dataflow.Core.Options;

public sealed class McpOptions
{
    public Dictionary<string, McpServerOptions> Servers { get; set; } = new();
}

public enum McpTransportType { Http, Stdio }

public sealed class McpServerOptions
{
    public bool Enabled { get; set; } = true;
    public McpTransportType Type { get; set; } = McpTransportType.Http;

    // Http
    public string? Endpoint { get; set; }
    public Dictionary<string, string>? Headers { get; set; }

    // Stdio
    public string? Command { get; set; }
    public string[]? Arguments { get; set; }
    public Dictionary<string, string?>? Env { get; set; }

    // Optional allow-list; empty/null = expose every tool the server offers
    public string[]? AllowedTools { get; set; }
}
