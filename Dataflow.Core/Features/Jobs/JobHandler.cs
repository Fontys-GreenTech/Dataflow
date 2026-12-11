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
            MinCoord = new Coordinaten { Breedtegraad = 0, Lengtegraad = 0 },
            MaxCoord = new Coordinaten { Breedtegraad = 0, Lengtegraad = 0 },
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
