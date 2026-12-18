using Dataflow.ResultStore;
using Dataflow.ResultStore.Jobs;
using Shouldly;

namespace Dataflow.Core.Tests;

internal sealed class JobStoreTests
{
    [TestCase(JobStatus.Completed)]
    [TestCase(JobStatus.Failed)]
    public void FinishRecordsStatusAndEndTime(JobStatus status)
    {
        var store = CreateStore();
        var job = Job.New();
        store.Add(job);
        store.Get(job.Id)!.Status.ShouldBe(JobStatus.Running);

        store.Finish(job.Id, status);

        var finished = store.Get(job.Id)!;
        finished.Status.ShouldBe(status);
        finished.CompletedAt.ShouldNotBeNull();
    }

    [Test]
    public void FinishDoesNotRestoreRemovedJob()
    {
        var store = CreateStore();
        var job = Job.New();
        store.Add(job);
        store.Remove(job.Id);

        store.Finish(job.Id, JobStatus.Completed);

        store.Get(job.Id).ShouldBeNull();
    }

    [Test]
    public void AddDropsExpiredJobsButKeepsRunningOnes()
    {
        var store = CreateStore(expirationTimeInHours: 0);
        var finished = Job.New();
        var running = Job.New();
        store.Add(finished);
        store.Add(running);
        store.Finish(finished.Id, JobStatus.Completed);

        store.Add(Job.New());

        store.Get(finished.Id).ShouldBeNull();
        store.Get(running.Id).ShouldNotBeNull();
    }

    private static JobStore CreateStore(int expirationTimeInHours = 1) =>
        new(Microsoft.Extensions.Options.Options.Create(
            new ResultStoreOptions { ExpirationTimeInHours = expirationTimeInHours }));
}
