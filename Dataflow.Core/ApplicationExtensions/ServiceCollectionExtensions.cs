using System;
using System.Globalization;
using Dataflow.Core.Diagnostics;
using Dataflow.ResultStore.ApplicationExtensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
        services.AddTestLogGenerator(configuration);
        services.AddTestTraceGenerator(configuration);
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

    private static IServiceCollection AddTestLogGenerator(this IServiceCollection services, IConfiguration configuration)
    {
        if (TryGetGeneratorInterval(configuration.GetSection("Logging:TestLogGenerator"), out var interval))
        {
            services.AddHostedService(provider => new TestLogGenerator(
                provider.GetRequiredService<ILogger<TestLogGenerator>>(),
                interval));
        }

        return services;
    }

    private static IServiceCollection AddTestTraceGenerator(this IServiceCollection services, IConfiguration configuration)
    {
        if (TryGetGeneratorInterval(configuration.GetSection("Logging:TestTraceGenerator"), out var interval))
        {
            services.AddHostedService(provider => new TestTraceGenerator(
                provider.GetRequiredService<ILogger<TestTraceGenerator>>(),
                provider.GetRequiredService<DataflowMetrics>(),
                interval));
        }

        return services;
    }

    /// <summary>
    /// Reads <c>Enabled</c> and <c>IntervalInSeconds</c> (default 5) from a test generator section.
    /// </summary>
    private static bool TryGetGeneratorInterval(IConfigurationSection section, out TimeSpan interval)
    {
        interval = default;

        if (!bool.TryParse(section["Enabled"], out var enabled) || !enabled)
        {
            return false;
        }

        var intervalInSeconds = int.TryParse(section["IntervalInSeconds"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) && seconds > 0
            ? seconds
            : 5;

        interval = TimeSpan.FromSeconds(intervalInSeconds);
        return true;
    }

    private static IServiceCollection AddDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataflowResultStore(configuration);
        return services;
    }
}
