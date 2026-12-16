using Dataflow.ResultStore.Jobs;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NeoSmart.Caching.Sqlite;

namespace Dataflow.ResultStore.ApplicationExtensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDataflowResultStore(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(ResultStoreOptions.SectionName);
        var settings = section.Get<ResultStoreOptions>();
        if (settings is not { CleanupIntervalInHours: > 0, ExpirationTimeInHours: > 0 })
            throw new InvalidOperationException(
                $"{ResultStoreOptions.SectionName}:CleanupIntervalInHours and ExpirationTimeInHours must be greater than 0.");

        var dirPath = settings.CacheDirectory ?? Path.Join(Path.GetTempPath(), "dataflow");
        if (!Directory.Exists(dirPath))
            Directory.CreateDirectory(dirPath);
        var cacheFilePath = Path.Join(dirPath, "cache.db");

        services.AddSqliteCache(options =>
            {
                options.CleanupInterval = TimeSpan.FromHours(settings.CleanupIntervalInHours);
                options.CachePath = cacheFilePath;
            }
        );

        services.Configure<ResultStoreOptions>(section);
        services.AddSingleton<WaarnemingResultStore>();
        services.AddSingleton<JobStore>();

        return services;
    }
}
