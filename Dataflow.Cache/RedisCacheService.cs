using System.Text.Json;
using Dataflow.Core.Options;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace Dataflow.Cache;

public class RedisCacheService(IDistributedCache cache, IOptions<RedisCacheOptions> options)
{
    public T? GetCachedData<T>(string key)
    {
        string? jsonData = cache.GetString(key);
        if (jsonData == null)
            return default(T);
        return JsonSerializer.Deserialize<T>(jsonData);
    }

    public void SetCachedData<T>(string key, T data)
    {
        var cacheEntryOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = new TimeSpan(options.Value.CacheDurationInHours, 0, 0)
        };
        var jsonData = JsonSerializer.Serialize(data);
        cache.SetString(key, jsonData, cacheEntryOptions);
    }
}
