using System;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using Dataflow.Core.Agents;
using Dataflow.Core.Options;
using Dataflow.Core.Diagnostics;
using Dataflow.Core.Features;
using Dataflow.Core.Features.Jobs;
using Dataflow.Core.Features.Waarnemingen;
using Dataflow.ResultStore.ApplicationExtensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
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
        services.AddDataflowMetrics(configuration);

        services.AddScoped<JobHandler>();
        services.AddScoped<WaarnemingHandler>();

        return services;
    }

    private static IServiceCollection AddDataflowMetrics(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<LlmPricingOptions>(configuration.GetSection(LlmPricingOptions.SectionName));
        services.AddSingleton<DataflowMetrics>();

        // Whole-machine CPU, memory, network and disk metrics.
        services.AddHostedService<SystemMetrics>();

        return services;
    }

    public static IServiceCollection AddAgents(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(nameof(AgentOptions)).Get<AgentOptions>() ?? new();

        services.Configure<McpOptions>(configuration.GetSection(nameof(McpOptions)));
        services.AddSingleton<McpToolProvider>();
        services.AddHostedService(sp => sp.GetRequiredService<McpToolProvider>());

        services.AddAgent<FormattingAgent>(AgentNames.Formatting, options);
        services.AddAgent<ValidationAgent>(AgentNames.Validation, options);
        return services;
    }

    private static void AddAgent<TAgent>(this IServiceCollection services, string name, AgentOptions all)
        where TAgent : class
    {
        if (!all.Agents.TryGetValue(name, out var cfg))
            throw new InvalidOperationException($"AgentOptions:Agents:{name} is not configured.");
        if (string.IsNullOrWhiteSpace(cfg.ApiKey))
            throw new InvalidOperationException($"AgentOptions:Agents:{name}:ApiKey is not configured.");

        services.AddKeyedSingleton<AgentModelOptions>(name, cfg);

        services.AddKeyedSingleton<IChatCompletionService>(name, (sp, _) =>
            new OpenAIChatCompletionService(
                modelId: cfg.ModelId,
                apiKey: cfg.ApiKey,
                httpClient: new HttpClient { BaseAddress = new Uri(cfg.Endpoint) },
                loggerFactory: sp.GetService<ILoggerFactory>()));

        services.AddKeyedTransient<Kernel>(name, (sp, _) =>
        {
            var kernel = new Kernel(sp);
            kernel.Plugins.AddRange(sp.GetRequiredService<McpToolProvider>().GetPlugins(cfg.McpServers));
            return kernel;
        });

        services.AddScoped<TAgent>();
    }

    private static IServiceCollection AddDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataflowResultStore(configuration);
        return services;
    }
}
