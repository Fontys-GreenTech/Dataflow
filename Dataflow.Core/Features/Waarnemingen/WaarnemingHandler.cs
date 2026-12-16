using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Cache;
using Dataflow.Cache.Models;
using Dataflow.Core.Agents;
using Dataflow.Core.Options;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.Logging;

namespace Dataflow.Core.Features.Waarnemingen;

public class WaarnemingHandler(ILogger<WaarnemingHandler> logger, FormattingAgent formatting, ComparisonAgent comparison, WaarnemingResultStore store, RedisCacheService redisCache)
{
    public async Task CollectWaarnemingenAsync(CollectWaarnemingenRequest request, CancellationToken ct)
    {
        MergeResult? cashedData = redisCache.GetCachedData<MergeResult>(CacheKey.ToKey(request));
        if (cashedData == null)
        {
            logger.CollectingWaarnemingen(request.JobId, request);
            var waarnemingen = await formatting.CollectAsync(request.JobId,
                request.MinCoord, request.MaxCoord,
                request.DateFrom, request.DateTo,
                ct
            );

            logger.ComparingWaarnemingen(request.JobId);
            var comparisons = await comparison.CompareAsync(request.JobId, waarnemingen, ct);

            await store.SetAsync(request.JobId, comparisons, ct);
            redisCache.SetCachedData(CacheKey.ToKey(request), cashedData, RedisCacheOptions.cacheDuration);
            logger.StoredWaarnemingen(request.JobId, comparisons.Waarnemingen.Count);
        }
        else
        {
            await store.SetAsync(request.JobId, cashedData, ct);
        }
    }
}
