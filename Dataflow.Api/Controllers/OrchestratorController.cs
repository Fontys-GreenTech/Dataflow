using System;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Api.RequestModels;
using Dataflow.Api.ResponseModels;
using Dataflow.Core.Features.Jobs;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.AspNetCore.Mvc;

namespace Dataflow.Api.Controllers;

[ApiController]
[Route("orchestrator")]
public class OrchestratorController(JobHandler handler) : ControllerBase
{

    [HttpGet("{jobId:guid}", Name = "GetJob")]
    public async Task<OrchestratorResponse> FetchRequest([FromRoute] Guid jobId, CancellationToken ct)
    {
        if (jobId == Guid.Empty)
            return OrchestratorResponse.Error(jobId, "Job id is invalid.");

        var data = handler.GetJob(jobId);
        if (data is null)
            return OrchestratorResponse.Error(jobId, "Job not found.");

        return OrchestratorResponse.GetOk(jobId, "success", data);
    }

    [HttpPost(Name = "CreateJob")]
    public async Task<OrchestratorResponse> CreateRequest([FromBody] GetWaarnemingenRequest request, CancellationToken ct)
    {
        var min = new Coordinaten(request.MinLong, request.MinLat);
        var max = new Coordinaten(request.MaxLong, request.MaxLat);
        var job = handler.CreateJob(min, max, request.From, request.To);
        return OrchestratorResponse.CreateOk(job.Id, "Request created");
    }

}
