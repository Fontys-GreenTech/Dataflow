using System;
using Dataflow.Core.Agents;
using Dataflow.Core.Options;
using Dataflow.ResultStore.ApplicationExtensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using ModelContextProtocol.Client;

namespace Dataflow.Core.ApplicationExtensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataflowCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PromptExecutionOptions>(configuration.GetSection(nameof(PromptExecutionOptions)));
        services.AddSingleton<ITokenUsageMonitor, TokenUsageMonitor>();

        // Caching layer for Core -> Formatting agent
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis");
            options.InstanceName = "dataflow:";
        });

        services.AddAgents(configuration);

        services.AddDependencies(configuration);
        return services;
    }

    public static IServiceCollection AddAgents(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(nameof(AgentOptions)).Get<AgentOptions>();
        if (string.IsNullOrWhiteSpace(options!.ApiKey))
            throw new InvalidOperationException("AgentOptions:ApiKey is not configured.");

        services.Configure<McpOptions>(configuration.GetSection(nameof(McpOptions)));
        services.AddSingleton<McpToolProvider>();
        services.AddHostedService(sp => sp.GetRequiredService<McpToolProvider>());

        // TODO: Separate model/key/mcp for different agents
        IKernelBuilder kernelBuilder = services.AddKernel();
        kernelBuilder.AddOpenAIChatCompletion(
            modelId: options.ModelId,
            endpoint: new Uri(options.Endpoint),
            apiKey: options.ApiKey);

        services.AddTransient(sp =>
        {
            // keep any plugins registered normally in DI, then add the MCP ones
            var kernel = new Kernel(sp, new KernelPluginCollection(sp.GetServices<KernelPlugin>()));
            kernel.Plugins.AddRange(sp.GetRequiredService<McpToolProvider>().Plugins);
            return kernel;
        });

        services.AddScoped<FormattingAgent>();
        services.AddScoped<ValidationAgent>();

        return services;
    }

    private static IServiceCollection AddDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataflowResultStore(configuration);
        return services;
    }
}
