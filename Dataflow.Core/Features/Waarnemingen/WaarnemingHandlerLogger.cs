using System;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.Logging;

namespace Dataflow.Core.Features.Waarnemingen;

public static partial class WaarnemingHandlerLogger
{
    [LoggerMessage(Level = LogLevel.Information, Message = "[Job {jobId}] Collecting waarnemingen {Request}")]
    public static partial void CollectingWaarnemingen(this ILogger<WaarnemingHandler> logger, Guid jobId, CollectWaarnemingenRequest request);

    [LoggerMessage(Level = LogLevel.Information, Message = "[Job {jobId}] Comparing waarnemingen")]
    public static partial void ComparingWaarnemingen(this ILogger<WaarnemingHandler> logger, Guid jobId);

    [LoggerMessage(Level = LogLevel.Information, Message = "[Job {jobId}] Stored {Count} waarnemingen")]
    public static partial void StoredWaarnemingen(this ILogger<WaarnemingHandler> logger, Guid jobId, int count);

}
