using System.Linq;
using Dataflow.Api.ExportModules;
using Dataflow.Core.ApplicationExtensions;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SharpGrip.FluentValidation.AutoValidation.Mvc.Extensions;

namespace Dataflow.Api.ApplicationExtensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataflowApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddOpenApi();
        services.AddHealthChecks();

        services.AddExportModules(configuration);
        services.AddDependencies(configuration);

        services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Transient, includeInternalTypes: true);
        services.AddFluentValidationAutoValidation();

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
