using System.ComponentModel;
using Dataflow.ResultStore.Serialization;

namespace Dataflow.ResultStore.Job;

[Description("Een job.")]
public sealed record Job : IJsonSerializable<Job>
{

    // ── Internal Fields ─────────────────────────────────────────

    public required Guid Id { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; set; }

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
