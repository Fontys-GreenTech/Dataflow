using System;
using Microsoft.Extensions.Logging;

namespace Dataflow.Core.Features.Jobs;

public static partial class JobHandlerLogger
{
    [LoggerMessage(Level = LogLevel.Error, Message = "[Job {JobId}] failed")]
    public static partial void JobFailure(this ILogger<JobHandler> logger, Guid jobId, Exception ex);
}
