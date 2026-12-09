using System;
using Dataflow.Core.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dataflow.Monitoring.Generators.ApplicationExtensions;

public static class ServiceCollectionExtensions
{
    // How often the test log and trace generators write a batch.
    private static readonly TimeSpan GeneratorInterval = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Registers the test log and trace generators. Both write fake telemetry every second,
    /// to check that logs, traces and metrics reach Seq.
    /// </summary>
    public static IServiceCollection AddMonitoringGenerators(this IServiceCollection services)
    {
        services.AddHostedService(provider => new TestLogGenerator(
            provider.GetRequiredService<ILogger<TestLogGenerator>>(),
            GeneratorInterval));

        services.AddHostedService(provider => new TestTraceGenerator(
            provider.GetRequiredService<ILogger<TestTraceGenerator>>(),
            provider.GetRequiredService<DataflowMetrics>(),
            GeneratorInterval));

        return services;
    }

    /// <summary>
    /// Registers the CPU and memory load generator, configured from <c>Logging:LoadGenerator</c>
    /// (see <see cref="LoadGeneratorOptions"/>).
    /// </summary>
    public static IServiceCollection AddLoadGenerator(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(LoadGeneratorOptions.SectionName).Get<LoadGeneratorOptions>() ?? new LoadGeneratorOptions();
        services.AddHostedService(provider => new LoadGenerator(
            provider.GetRequiredService<ILogger<LoadGenerator>>(),
            options));

        return services;
    }
}
