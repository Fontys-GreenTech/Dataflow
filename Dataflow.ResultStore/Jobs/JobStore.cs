using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Dataflow.ResultStore.Jobs;

/// <summary>
/// In-memory store of jobs. Every job stays retrievable through <see cref="GetAll"/> and
/// <see cref="Get"/>; <see cref="GetNextAsync"/> hands out each added job exactly once, in the order it was added.
/// </summary>
public class JobStore
{
    private readonly ConcurrentDictionary<Guid, Jobs.Job> _jobs = new();
    private readonly Channel<Guid> _pending = Channel.CreateUnbounded<Guid>();

    public void Add(Jobs.Job job)
    {
        if (!_jobs.TryAdd(job.Id, job))
            throw new InvalidOperationException($"Job {job.Id} already exists.");
        _pending.Writer.TryWrite(job.Id);
    }

    public Jobs.Job? Get(Guid id) => _jobs.GetValueOrDefault(id);

    /// <summary>Records how a job ended. Does nothing if the job was removed in the meantime.</summary>
    public void Finish(Guid id, JobStatus status)
    {
        // Replace rather than mutate, so readers never see a half-updated job
        if (_jobs.TryGetValue(id, out var job))
            _jobs.TryUpdate(id, job with { Status = status, CompletedAt = DateTimeOffset.Now }, job);
    }

    public IReadOnlyList<Jobs.Job> GetAll() =>
        _jobs.Values.OrderBy(job => job.CreatedAt).ToList();

    /// <summary>Waits for and returns the next job that has not been handed out yet.</summary>
    public async Task<Jobs.Job> GetNextAsync(CancellationToken ct = default)
    {
        while (true)
        {
            var id = await _pending.Reader.ReadAsync(ct);
            if (_jobs.TryGetValue(id, out var job))
                return job; // skip jobs removed before they were picked up
        }
    }

    public bool Remove(Guid id) => _jobs.TryRemove(id, out _);
}
