using System;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Job;
using Dataflow.ResultStore.Serialization;

namespace Dataflow.Api.ResponseModels;

public class OrchestratorResponse : IJsonSerializable<OrchestratorResponse>
{

    public OrchestratorResponse(string jobId, bool errored, string message, Job? data = null)
    {
        JobId = jobId;
        Errored = errored;
        Message = message;
        Data = data;
    }

    public string JobId { get; init; }
    public bool Errored { get; init; }
    public string Message { get; init; }

    public Job? Data { get; init; }

    public static OrchestratorResponse Error(Guid jobId, string message)
    {
        return new OrchestratorResponse(jobId.ToString(), true, message);
    }

    public static OrchestratorResponse GetOk(Guid jobId, string message, Job data)
    {
        return new OrchestratorResponse(jobId.ToString(), false, message, data);
    }

    public static OrchestratorResponse CreateOk(Guid jobId, string message)
    {
        return new OrchestratorResponse(jobId.ToString(), false, message);
    }

}
