using Dataflow.ResultStore.Jobs;
using Shouldly;

namespace Dataflow.Core.Tests;

internal sealed class JobStoreTests
{
    [TestCase(JobStatus.Completed)]
    [TestCase(JobStatus.Failed)]
    public void FinishRecordsStatusAndEndTime(JobStatus status)
    {
        var store = new JobStore();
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
        var store = new JobStore();
        var job = Job.New();
        store.Add(job);
        store.Remove(job.Id);

        store.Finish(job.Id, JobStatus.Completed);

        store.Get(job.Id).ShouldBeNull();
    }
}
