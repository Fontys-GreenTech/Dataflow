using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Agents;
using Dataflow.ResultStore.Job;
using Microsoft.Extensions.Logging;

namespace Dataflow.Core.Features.Waarnemingen;

public class WaarnemingHandler(ILogger<WaarnemingHandler> logger, FormattingAgent formatting, ComparisonAgent comparison, JobStore jobs)
{
    public async Task CollectWaarnemingenAsync(CollectWaarnemingenRequest request, CancellationToken ct)
    {
        logger.CollectingWaarnemingen(request.JobId, request);
        var waarnemingen = await formatting.CollectAsync(request.JobId,
            request.MinCoord, request.MaxCoord,
            request.DateFrom, request.DateTo,
        ct);

        logger.Log(LogLevel.Information, "Waarnemingen: {0}", waarnemingen);

        logger.ComparingWaarnemingen(request.JobId);
        var comparisons = await comparison.CompareAsync(request.JobId, waarnemingen, ct);

        logger.Log(LogLevel.Information, "Comparisons: {0}", comparisons);

    }
}
