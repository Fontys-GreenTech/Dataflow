using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Dataflow.ResultStore.Job;

/// <summary>
/// In-memory store of jobs. Every job stays retrievable through <see cref="GetAll"/> and
/// <see cref="Get"/>; <see cref="GetNextAsync"/> hands out each added job exactly once, in the order it was added.
/// </summary>
public class JobStore
{
    private readonly ConcurrentDictionary<Guid, Job> _jobs = new();
    private readonly Channel<Guid> _pending = Channel.CreateUnbounded<Guid>();

    public void Add(Job job)
    {
        if (!_jobs.TryAdd(job.Id, job))
            throw new InvalidOperationException($"Job {job.Id} already exists.");
        _pending.Writer.TryWrite(job.Id);
    }

    public Job? Get(Guid id) => _jobs.GetValueOrDefault(id);

    public IReadOnlyList<Job> GetAll() =>
        _jobs.Values.OrderBy(job => job.CreatedAt).ToList();

    /// <summary>Waits for and returns the next job that has not been handed out yet.</summary>
    public async Task<Job> GetNextAsync(CancellationToken ct = default)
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
