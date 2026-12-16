using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Dataflow.ResultStore.Jobs;

/// <summary>
/// In-memory store of jobs. A finished job is dropped <see cref="ResultStoreOptions.ExpirationTimeInHours"/>
/// after it ended, the next time a job is added. Running jobs are never dropped.
/// </summary>
public class JobStore(IOptions<ResultStoreOptions> options)
{
    private readonly ConcurrentDictionary<Guid, Jobs.Job> _jobs = new();
    private readonly TimeSpan _retention = TimeSpan.FromHours(options.Value.ExpirationTimeInHours);

    public void Add(Jobs.Job job)
    {
        RemoveExpired();
        if (!_jobs.TryAdd(job.Id, job))
            throw new InvalidOperationException($"Job {job.Id} already exists.");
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

    public bool Remove(Guid id) => _jobs.TryRemove(id, out _);

    private void RemoveExpired()
    {
        var cutoff = DateTimeOffset.Now - _retention;
        foreach (var (id, job) in _jobs)
        {
            if (job.CompletedAt <= cutoff)
                _jobs.TryRemove(id, out _);
        }
    }
}
