using System;
using Dataflow.ResultStore.Serialization;

namespace Dataflow.Api.ResponseModels;

public class OrchestratorResponse<T> : IJsonSerializable<OrchestratorResponse<T>> where T : class
{

    public OrchestratorResponse(string jobId, bool errored, string message, T? data = null)
    {
        JobId = jobId;
        Errored = errored;
        Message = message;
        Data = data;
    }

    public string JobId { get; init; }
    public bool Errored { get; init; }
    public string Message { get; init; }

    public T? Data { get; init; }

    public static OrchestratorResponse<T> Error(Guid jobId, string message)
    {
        return new OrchestratorResponse<T>(jobId.ToString(), true, message);
    }

    public static OrchestratorResponse<T> GetOk(Guid jobId, string message, T data)
    {
        return new OrchestratorResponse<T>(jobId.ToString(), false, message, data);
    }

    public static OrchestratorResponse<T> CreateOk(Guid jobId, string message)
    {
        return new OrchestratorResponse<T>(jobId.ToString(), false, message);
    }

}
