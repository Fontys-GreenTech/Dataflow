using System;
using System.Collections.Generic;
using Dataflow.Api.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Dataflow.Api.ApplicationExtensions;

internal static class OpenTelemetryExtensions
{

    public static IServiceCollection AddOpenTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSeqLogging(configuration);
        services.AddSeqTraceLogging(configuration);
        services.AddSeqMetricLogging(configuration);

        return services;
    }

    private static IServiceCollection AddSeqLogging(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = OpenTelemetrySettings.From(configuration);
        var endpoint = settings.RequireEndpoint("EndpointUrl");

        services.AddLogging(logging => logging.AddOpenTelemetry(openTelemetryLoggerOptions =>
        {
            openTelemetryLoggerOptions.SetResourceBuilder(settings.CreateResourceBuilder());

            openTelemetryLoggerOptions.IncludeScopes = true;
            openTelemetryLoggerOptions.IncludeFormattedMessage = true;

            openTelemetryLoggerOptions.AddOtlpExporter(exporter =>
            {
                exporter.Endpoint = endpoint;
                exporter.Protocol = settings.Protocol;
                exporter.Headers = settings.Headers;
            });
        }));

        return services;
    }

    private static IServiceCollection AddSeqTraceLogging(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = OpenTelemetrySettings.From(configuration);
        var endpoint = settings.RequireEndpoint("TracesEndpointUrl");

        services.AddOpenTelemetry()
            .WithTracing(tracing => tracing
                .SetResourceBuilder(settings.CreateResourceBuilder())
                // Picks up ActivitySources named "Dataflow", "Dataflow.Core", etc.
                .AddSource("Dataflow*")
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = endpoint;
                    exporter.Protocol = settings.Protocol;
                    exporter.Headers = settings.Headers;
                }));

        return services;
    }

    private static IServiceCollection AddSeqMetricLogging(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = OpenTelemetrySettings.From(configuration);
        var endpoint = settings.RequireEndpoint("MetricsEndpointUrl");

        var exportIntervalInSeconds = settings.Section.GetValue<int?>("MetricsExportIntervalInSeconds") ?? 10;
        if (exportIntervalInSeconds <= 0)
        {
            throw new ConfigException("Logging:OpenTelemetry:MetricsExportIntervalInSeconds must be greater than 0");
        }

        services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics
                .SetResourceBuilder(settings.CreateResourceBuilder())
                .AddMeter("Dataflow*")
                .AddMeter("System.Runtime")
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddOtlpExporter((exporter, metricReaderOptions) =>
                {
                    exporter.Endpoint = endpoint;
                    exporter.Protocol = settings.Protocol;
                    exporter.Headers = settings.Headers;

                    metricReaderOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = exportIntervalInSeconds * 1000;
                    metricReaderOptions.TemporalityPreference = MetricReaderTemporalityPreference.Delta;
                }));

        return services;
    }

    /***
     * Shared OTLP settings from <c>Logging:OpenTelemetry</c>, used by log, trace and metric export.
     */
    private sealed record OpenTelemetrySettings(
        IConfigurationSection Section,
        string ServiceName,
        string Environment,
        OtlpExportProtocol Protocol,
        string Headers)
    {
        public static OpenTelemetrySettings From(IConfiguration configuration)
        {
            var section = configuration.GetSection("Logging:OpenTelemetry");

            // Logging:OpenTelemetry:Environment from appsettings, falling back to the .NET environment (ASPNETCORE_ENVIRONMENT / DOTNET_ENVIRONMENT).
            var environment = section.GetValue<string>("Environment")
                              ?? configuration[HostDefaults.EnvironmentKey]
                              ?? Environments.Production;

            var serviceName = section.GetValue<string>("ServiceName")
                              ?? configuration[HostDefaults.ApplicationKey]
                              ?? "Dataflow.Api";

            var protocolString = section.GetValue<string>("Protocol");
            if (!Enum.TryParse<OtlpExportProtocol>(protocolString, out var protocol))
            {
                throw new ConfigException($"Logging:OpenTelemetry:Protocol must be one of {string.Join(", ", Enum.GetNames<OtlpExportProtocol>())}, got '{protocolString}'");
            }

            var headers = section.GetValue<string>("Headers")
                          ?? throw new ConfigException("Missing configuration value Logging:OpenTelemetry:Headers");

            return new OpenTelemetrySettings(section, serviceName, environment, protocol, headers);
        }

        public Uri RequireEndpoint(string key)
        {
            var value = Section.GetValue<string>(key);
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            {
                throw new ConfigException($"Missing or invalid configuration value Logging:OpenTelemetry:{key}");
            }

            return uri;
        }

        public ResourceBuilder CreateResourceBuilder() =>
            ResourceBuilder.CreateEmpty()
                .AddService(ServiceName)
                .AddAttributes(new Dictionary<string, object>
                {
                    ["deployment.environment"] = Environment.ToLowerInvariant()
                });
    }
}
