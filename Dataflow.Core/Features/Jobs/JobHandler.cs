using System;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Features.Waarnemingen;
using Dataflow.ResultStore.Job;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dataflow.Core.Features.Jobs;

public class JobHandler(JobStore jobs, IServiceScopeFactory scopeFactory, ILogger<JobHandler> logger)
{
    public Job CreateJob()
    {
        var job = Job.New();
        jobs.Add(job);

        var collectRequest = new CollectWaarnemingenRequest
        {
            // TODO: From request
            MinCoord = new Coordinaten { Lengtegraad = 4.94785, Breedtegraad = 51.52950 },
            MaxCoord = new Coordinaten { Lengtegraad = 5.13545, Breedtegraad = 51.61785 },
            DateFrom = new DateOnly(2026, 6, 11),
            DateTo = new DateOnly(2026, 12, 11),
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
            }
            catch (Exception ex)
            {
                // Nothing awaits this task, so without this the failure would vanish
                logger.LogError(ex, "[Job {JobId}] failed", job.Id);
            }
        });

        return job;
    }

    public Job? GetJob(Guid id)
    {
        return jobs.Get(id);
    }
}
