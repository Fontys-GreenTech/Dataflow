using System;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Features.Waarnemingen;
using Dataflow.ResultStore.Job;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.Core.Features.Jobs;

public class JobHandler(JobStore jobs, WaarnemingHandler waarnemingHandler)
{
    public Job CreateJob()
    {
        var job = Job.New();
        jobs.Add(job);

        var collectRequest = new CollectWaarnemingenRequest
        {
            // TODO: From request
            MinCoord = new Coordinaten { Breedtegraad = 51.5282, Lengtegraad = 5.0474 },
            MaxCoord = new Coordinaten { Breedtegraad = 51.5828, Lengtegraad = 5.1352 },
            DateFrom = DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(-6),
            DateTo = DateOnly.FromDateTime(DateTime.UtcNow),
            JobId = job.Id
        };

        Task.Run(() => waarnemingHandler.CollectWaarnemingenAsync(collectRequest, CancellationToken.None));

        return job;
    }

    public Job? GetJob(Guid id)
    {
        return jobs.Get(id);
    }
}
