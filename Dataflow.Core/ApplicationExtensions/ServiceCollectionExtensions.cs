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
        services.AddTestLogGenerator(configuration);
        return services;
    }

    private static IServiceCollection AddTestLogGenerator(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("Logging:TestLogGenerator");

        if (!bool.TryParse(section["Enabled"], out var enabled) || !enabled)
        {
            return services;
        }

        var intervalInSeconds = int.TryParse(section["IntervalInSeconds"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) && seconds > 0
            ? seconds
            : 5;

        services.AddHostedService(provider => new TestLogGenerator(
            provider.GetRequiredService<ILogger<TestLogGenerator>>(),
            TimeSpan.FromSeconds(intervalInSeconds)));

        return services;
    }

    private static IServiceCollection AddDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataflowResultStore(configuration);
        return services;
    }
}
