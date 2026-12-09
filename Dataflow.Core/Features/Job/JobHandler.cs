using System;
using Dataflow.ResultStore.Job;

namespace Dataflow.Core.Features;

public class JobHandler(JobStore jobs)
{

    public Job CreateJob()
    {
        var job = Job.New();
        jobs.Add(job);

        // TODO: Michiel doe je ding HIER

        return job;
    }

    public Job? GetJob(Guid id)
    {
        return jobs.Get(id);
    }

}
