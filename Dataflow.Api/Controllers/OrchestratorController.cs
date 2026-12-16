using System;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Api.RequestModels;
using Dataflow.Api.ResponseModels;
using Dataflow.Core.Features.Jobs;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Jobs;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.AspNetCore.Mvc;

namespace Dataflow.Api.Controllers;

[ApiController]
[Route("orchestrator")]
public class OrchestratorController(JobHandler handler, WaarnemingResultStore store) : ControllerBase
{

    [HttpGet("{jobId:guid}", Name = "GetJob")]
    public async Task<OrchestratorResponse<Job>> FetchRequest([FromRoute] Guid jobId, CancellationToken ct)
    {
        if (jobId == Guid.Empty)
            return OrchestratorResponse<Job>.Error(jobId, "Job id is invalid.");

        var data = handler.GetJob(jobId);
        if (data is null)
            return OrchestratorResponse<Job>.Error(jobId, "Job not found.");

        return OrchestratorResponse<Job>.GetOk(jobId, "success", data);
    }

    [HttpGet("{jobId:guid}/waarnemingen", Name = "GetJobWaarnemingen")]
    public async Task<OrchestratorResponse<MergeResult>> FetchWaarnemingen([FromRoute] Guid jobId, CancellationToken ct)
    {
        if (jobId == Guid.Empty)
            return OrchestratorResponse<MergeResult>.Error(jobId, "Job id is invalid.");

        // Read the job first: it only becomes Completed after its result is stored, so Completed without a result means expired.
        var job = handler.GetJob(jobId);

        // Cached results are on disk and outlive the in-memory job store, so an unknown job can still have one.
        var result = await store.GetAsync(jobId, ct);
        if (result is not null)
            return OrchestratorResponse<MergeResult>.GetOk(jobId, "success", result);

        return OrchestratorResponse<MergeResult>.Error(jobId, job?.Status switch
        {
            null => "Job not found.",
            JobStatus.Running => "Job is still running.",
            JobStatus.Failed => "Job failed.",
            _ => "Waarnemingen for this job have expired."
        });
    }

    [HttpPost(Name = "CreateJob")]
    public async Task<OrchestratorResponse<Job>> CreateRequest([FromBody] GetWaarnemingenRequest request, CancellationToken ct)
    {
        var min = new Coordinaten(request.MinLong, request.MinLat);
        var max = new Coordinaten(request.MaxLong, request.MaxLat);
        var job = handler.CreateJob(min, max, request.From, request.To);
        return OrchestratorResponse<Job>.CreateOk(job.Id, "Request created");
    }

}
