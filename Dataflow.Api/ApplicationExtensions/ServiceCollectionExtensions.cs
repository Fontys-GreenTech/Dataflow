using System;
using System.Collections.Generic;
using System.Linq;
using Dataflow.Api.Exceptions;
using Dataflow.Api.ExportModules;
using Dataflow.Core.ApplicationExtensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;

namespace Dataflow.Api.ApplicationExtensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataflowApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddOpenApi();

        services.AddExportModules(configuration);
        services.AddDependencies(configuration);
        return services;
    }



    public static IServiceCollection AddLogging(this IServiceCollection services, IConfiguration configuration)
    {
        var openTelemetry = configuration.GetSection("Logging").GetSection("OpenTelemetry");

        // Logging:OpenTelemetry:Environment from appsettings, falling back to the .NET environment (ASPNETCORE_ENVIRONMENT / DOTNET_ENVIRONMENT).
        var environment = openTelemetry.GetValue<string>("Environment")
                                ?? configuration[HostDefaults.EnvironmentKey]
                                ?? Environments.Production;
        var endpointString = openTelemetry.GetValue<string>("EndpointUrl");
        var protocolString = openTelemetry.GetValue<string>("Protocol");
        var headersString =  openTelemetry.GetValue<string>("Headers");

        if (endpointString is null || protocolString is null || headersString is null)
        {
            throw new ConfigException("Missing configuration section OpenTelemetry endpoint, protocol and headers are missing");
        }

        var protocol = Enum.Parse<OtlpExportProtocol>(protocolString);

        services.AddLogging(logging => logging.AddOpenTelemetry(openTelemetryLoggerOptions =>
        {
            openTelemetryLoggerOptions.SetResourceBuilder(
                ResourceBuilder.CreateEmpty()
                    .AddService("GettingStarted")
                    .AddAttributes(new Dictionary<string, object>
                    {
                        ["deployment.environment"] = environment.ToLowerInvariant()
                    }));

            openTelemetryLoggerOptions.IncludeScopes = true;
            openTelemetryLoggerOptions.IncludeFormattedMessage = true;

            openTelemetryLoggerOptions.AddOtlpExporter(exporter =>
            {
                exporter.Endpoint = new Uri(endpointString);
                exporter.Protocol = protocol;
                exporter.Headers = headersString;
            });
        }));

        return services;
    }


    private static IServiceCollection AddDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataflowCore(configuration);
        return services;
    }

    private static IServiceCollection AddExportModules(this IServiceCollection services, IConfiguration configuration)
    {
        var moduleTypes = typeof(IExportModule).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(IExportModule).IsAssignableFrom(t));

        foreach (var type in moduleTypes)
            services.AddTransient(typeof(IExportModule), type);

        return services;
    }

}
