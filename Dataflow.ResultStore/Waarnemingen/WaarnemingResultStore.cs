using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace Dataflow.ResultStore.Waarnemingen;

/// <summary>Stores the comparison result of each job, keyed by job id.</summary>
public class WaarnemingResultStore
{
    private static DistributedCacheEntryOptions _entryOptions = null!;
    private static DistributedCacheEntryOptions EntryOptions => _entryOptions;

    private IDistributedCache _cache;

    public WaarnemingResultStore(IDistributedCache cache, IOptions<ResultStoreOptions> options)
    {
        var expirationTime = options.Value.ExpirationTimeInHours;
        _entryOptions = new()
        {
            SlidingExpiration = TimeSpan.FromHours(expirationTime) // Expires after not being used for N hours
        };
        _cache = cache;
    }

    private static string Key(Guid jobId) => $"waarnemingen:{jobId}";

    public Task SetAsync(Guid jobId, MergeResult result, CancellationToken ct = default) =>
        _cache.SetAsync(Key(jobId), JsonSerializer.SerializeToUtf8Bytes(result), EntryOptions, ct);

    public async Task<MergeResult?> GetAsync(Guid jobId, CancellationToken ct = default)
    {
        var bytes = await _cache.GetAsync(Key(jobId), ct);
        return bytes is null ? null : JsonSerializer.Deserialize<MergeResult>(bytes);
    }

    public Task RemoveAsync(Guid jobId, CancellationToken ct = default) =>
        _cache.RemoveAsync(Key(jobId), ct);
}
