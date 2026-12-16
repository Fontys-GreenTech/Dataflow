using System.Text.Json.Serialization;

namespace Dataflow.ResultStore.Jobs;

[JsonConverter(typeof(JsonStringEnumConverter<JobStatus>))]
public enum JobStatus
{
    Running,
    Completed,
    Failed
}
