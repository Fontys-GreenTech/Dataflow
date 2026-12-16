using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dataflow.Cache;

public static class CacheCollectionExtention
{
    public static IServiceCollection AddDataflowRedisCache(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RedisCacheOptions>(configuration.GetSection(nameof(RedisCacheOptions)));

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis");
            options.InstanceName = "dataflow:";
        });

        services.AddScoped<RedisCacheService>();

        return services;
    }
}
