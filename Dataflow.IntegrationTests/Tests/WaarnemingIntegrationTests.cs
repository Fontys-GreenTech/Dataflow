using System;
using System.Text.Json;
using System.Threading.Tasks;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarnemingen;
using Shouldly;

namespace Dataflow.IntegrationTests.Tests;

internal sealed class WaarnemingIntegrationTests : IntegrationTestBase
{
    [Test]
    public async Task GetWaarnemingenReturnsStoredResultForJob()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        Guid jobId = Guid.NewGuid();
        var waarneming = CreateWaarneming(id, jobId);

        await WaarnemingResultStore.SetAsync(jobId, new MergeResult { Waarnemingen = [waarneming], Samenvoegingen = [] });

        // Act
        var response = await Client.GetAsync(new Uri($"/orchestrator/{jobId}/waarnemingen", UriKind.Relative));

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);
        document.RootElement.GetProperty("errored").GetBoolean().ShouldBeFalse();
        var waarnemingen = document.RootElement.GetProperty("data").GetProperty("waarnemingen");
        waarnemingen.GetArrayLength().ShouldBe(1);
        waarnemingen[0].GetProperty("id").GetGuid().ShouldBe(id);
        waarnemingen[0].GetProperty("jobId").GetGuid().ShouldBe(jobId);
    }

    [Test]
    public async Task GetWaarnemingenReturnsErrorForUnknownJob()
    {
        var response = await Client.GetAsync(new Uri($"/orchestrator/{Guid.NewGuid()}/waarnemingen", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("errored").GetBoolean().ShouldBeTrue();
        document.RootElement.GetProperty("message").GetString().ShouldBe("Job not found.");
    }
}
