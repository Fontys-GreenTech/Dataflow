using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using ModelContextProtocol.Client;

namespace Dataflow.Core.Agents;

public sealed class McpToolProvider(
    IOptions<McpOptions> options,
    ILoggerFactory loggerFactory,
    ILogger<McpToolProvider> logger) : IHostedService, IAsyncDisposable
{
    private readonly List<McpClient> _clients = [];
    private Dictionary<string, KernelPlugin> _plugins = new(StringComparer.OrdinalIgnoreCase);

    public async Task StartAsync(CancellationToken ct)
    {
        var plugins = await Task.WhenAll(
            options.Value.Servers
                .Where(s => s.Value.Enabled)
                .Select(s => ConnectAsync(s.Key, s.Value, ct)));

        _plugins = plugins.OfType<KernelPlugin>()
            .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
    }

    private async Task<KernelPlugin?> ConnectAsync(string name, McpServerOptions cfg, CancellationToken ct)
    {
        try
        {
            IClientTransport transport = cfg.Type switch
            {
                McpTransportType.Http => new HttpClientTransport(new HttpClientTransportOptions
                {
                    Name = name,
                    Endpoint = new Uri(cfg.Endpoint ?? throw new InvalidOperationException($"MCP '{name}': Endpoint missing")),
                    AdditionalHeaders = cfg.Headers
                }, loggerFactory),

                McpTransportType.Stdio => new StdioClientTransport(new StdioClientTransportOptions
                {
                    Name = name,
                    Command = cfg.Command ?? throw new InvalidOperationException($"MCP '{name}': Command missing"),
                    Arguments = cfg.Arguments,
                    EnvironmentVariables = cfg.Env
                }, loggerFactory),

                _ => throw new NotSupportedException()
            };

            var client = await McpClient.CreateAsync(transport, cancellationToken: ct);
            lock (_clients) _clients.Add(client);

            var tools = await client.ListToolsAsync(cancellationToken: ct);
            var selected = cfg.AllowedTools is { Length: > 0 } allow
                ? tools.Where(t => allow.Contains(t.Name))
                : tools;

            var plugin = KernelPluginFactory.CreateFromFunctions(name, selected.Select(t => t.AsKernelFunction()));
            logger.LogInformation("MCP '{Server}' connected with {Count} tools", name, plugin.FunctionCount);
            return plugin;
        }
        catch (Exception ex)
        {
            // One broken server shouldn't take the whole app (or the other servers) down
            logger.LogError(ex, "MCP '{Server}' failed to connect, skipping", name);
            return null;
        }
    }

    public IEnumerable<KernelPlugin> GetPlugins(IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            // An agent without its tools can make up data, so fail instead of running without them
            if (!_plugins.TryGetValue(name, out var plugin))
                throw new InvalidOperationException($"MCP server '{name}' requested by an agent is not available.");
            yield return plugin;
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        foreach (var c in _clients) await c.DisposeAsync();
    }
}
