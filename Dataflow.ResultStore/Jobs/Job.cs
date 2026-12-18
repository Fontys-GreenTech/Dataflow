using System.ComponentModel;
using Dataflow.ResultStore.Serialization;

namespace Dataflow.ResultStore.Jobs;

[Description("Een job.")]
public sealed record Job : IJsonSerializable<Job>
{

    // ── Internal Fields ─────────────────────────────────────────

    public required Guid Id { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public JobStatus Status { get; init; } = JobStatus.Running;

    /// <summary>When the job ended, successfully or not. Null while it is running.</summary>
    public DateTimeOffset? CompletedAt { get; init; }

    public static Job New()
    {
        var jobId = Guid.NewGuid();
        var createdAt = DateTimeOffset.Now;

        return new Job()
        {
            Id = jobId,
            CreatedAt = createdAt,
        };
    }

}
