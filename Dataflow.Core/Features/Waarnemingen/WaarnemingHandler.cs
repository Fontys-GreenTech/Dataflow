using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Agents;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.Logging;

namespace Dataflow.Core.Features.Waarnemingen;

public class WaarnemingHandler(ILogger<WaarnemingHandler> logger, FormattingAgent formatting, ComparisonAgent comparison, WaarnemingResultStore store)
{
    public async Task CollectWaarnemingenAsync(CollectWaarnemingenRequest request, CancellationToken ct)
    {
        logger.CollectingWaarnemingen(request.JobId, request);
        var waarnemingen = await formatting.CollectAsync(request.JobId,
            request.MinCoord, request.MaxCoord,
            request.DateFrom, request.DateTo,
        ct);

        logger.ComparingWaarnemingen(request.JobId);
        var comparisons = await comparison.CompareAsync(request.JobId, waarnemingen, ct);

        await store.SetAsync(request.JobId, comparisons, ct);
        logger.StoredWaarnemingen(request.JobId, comparisons.Waarnemingen.Count);
    }
}
