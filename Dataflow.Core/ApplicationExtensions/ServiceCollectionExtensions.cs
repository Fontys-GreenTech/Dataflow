using Dataflow.Core.Diagnostics;
using Dataflow.Core.Features;
using Dataflow.ResultStore.ApplicationExtensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dataflow.Core.ApplicationExtensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataflowCore(this IServiceCollection services, IConfiguration configuration)
    {
        // Caching layer for Core -> Formatting agent
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis");
            options.InstanceName = "dataflow:";
        });

        services.AddDependencies(configuration);
        services.AddDataflowMetrics(configuration);

        services.AddScoped<JobHandler>();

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

    private static IServiceCollection AddDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataflowResultStore(configuration);
        return services;
    }
}
