using System;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Features.Waarnemingen;
using Dataflow.ResultStore.Jobs;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dataflow.Core.Features.Jobs;

public class JobHandler(JobStore jobs, IServiceScopeFactory scopeFactory, ILogger<JobHandler> logger)
{
    public Job CreateJob(Coordinaten min, Coordinaten max, DateOnly from, DateOnly to)
    {
        var job = Job.New();
        jobs.Add(job);

        var collectRequest = new CollectWaarnemingenRequest
        {
            MinCoord = min,
            MaxCoord = max,
            DateFrom = from,
            DateTo = to,
            JobId = job.Id
        };

        // The job outlives the HTTP request, so it needs its own DI scope:
        // the request scope (and the agents' kernels built from it) is disposed when the response is sent.
        Task.Run(async () =>
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var waarnemingHandler = scope.ServiceProvider.GetRequiredService<WaarnemingHandler>();
                await waarnemingHandler.CollectWaarnemingenAsync(collectRequest, CancellationToken.None);
                jobs.Finish(job.Id, JobStatus.Completed);
            }
            catch (Exception ex)
            {
                // Nothing awaits this task, so without this the failure would vanish
                logger.LogError(ex, "[Job {JobId}] failed", job.Id);
                jobs.Finish(job.Id, JobStatus.Failed);
            }
        });

        return job;
    }

    public Job? GetJob(Guid id)
    {
        return jobs.Get(id);
    }
}
