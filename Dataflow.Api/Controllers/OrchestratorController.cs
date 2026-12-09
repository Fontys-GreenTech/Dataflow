using System;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Api.ResponseModels;
using Dataflow.Core.Features;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Job;
using Dataflow.ResultStore.Waarneming;
using Microsoft.AspNetCore.Mvc;

namespace Dataflow.Api.Controllers;

[ApiController]
[Route("orchestrator")]
public class OrchestratorController(JobHandler handler) : ControllerBase
{

    [HttpGet(Name = "request")]
    public async Task<OrchestratorResponse> FetchRequest([FromRoute] Guid jobId, CancellationToken ct)
    {
        if (jobId == Guid.Empty)
            return OrchestratorResponse.Error(jobId, "Job id is invalid.");

        var data = handler.GetJob(jobId);
        if (data is null)
            return OrchestratorResponse.Error(jobId, "Job not found.");

        return OrchestratorResponse.GetOk(jobId, "success", data);
    }

    [HttpPost(Name = "request")]
    public async Task<OrchestratorResponse> CreateRequest(CancellationToken ct)
    {
        var job = handler.CreateJob();
        return OrchestratorResponse.CreateOk(job.Id, "Request created");
    }

}
