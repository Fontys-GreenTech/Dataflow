using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Dataflow.Cache;
using Dataflow.Core.Features.Waarnemingen;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Dataflow.IntegrationTests.Tests;

internal sealed class OrchestratorIntegrationTests : IntegrationTestBase
{
    [Test]
    public async Task GetJobReturnsErrorForUnknownJob()
    {
        var response = await Client.GetAsync(new Uri($"/orchestrator/{Guid.NewGuid()}", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("errored").GetBoolean().ShouldBeTrue();
        document.RootElement.GetProperty("message").GetString().ShouldBe("Job not found.");
    }

    [Test]
    public async Task GetJobReturnsErrorForEmptyId()
    {
        var response = await Client.GetAsync(new Uri($"/orchestrator/{Guid.Empty}", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("errored").GetBoolean().ShouldBeTrue();
        document.RootElement.GetProperty("message").GetString().ShouldBe("Job id is invalid.");
    }

    [Test]
    public async Task GetWaarnemingenReturnsErrorForEmptyId()
    {
        var response = await Client.GetAsync(new Uri($"/orchestrator/{Guid.Empty}/waarnemingen", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("errored").GetBoolean().ShouldBeTrue();
        document.RootElement.GetProperty("message").GetString().ShouldBe("Job id is invalid.");
    }

    [Test]
    public async Task JobUsesCachedResultWithoutCallingAgents()
    {
        var min = new Coordinaten(5.0, 51.0);
        var max = new Coordinaten(6.0, 52.0);
        var from = new DateOnly(2026, 2, 1);
        var to = new DateOnly(2026, 2, 28);
        Guid cachedId = Guid.NewGuid();
        var cached = new MergeResult { Waarnemingen = [CreateWaarneming(cachedId, Guid.NewGuid())], Samenvoegingen = [] };
        var key = CacheKey.ToKey(new CollectWaarnemingenRequest { MinCoord = min, MaxCoord = max, DateFrom = from, DateTo = to, JobId = Guid.Empty });
        using (var scope = Factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<RedisCacheService>().SetCachedData(key, cached);
        }

        var create = await Client.PostAsJsonAsync(new Uri("/orchestrator", UriKind.Relative), new
        {
            minLat = 51.0,
            maxLat = 52.0,
            minLong = 5.0,
            maxLong = 6.0,
            from = "2026-02-01",
            to = "2026-02-28"
        });
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        Guid jobId = created.RootElement.GetProperty("jobId").GetGuid();

        // Job runs in the background; wait for the cached result to be stored under the new job id.
        JsonElement waarnemingen = default;
        for (int i = 0; i < 50; i++)
        {
            var result = await Client.GetAsync(new Uri($"/orchestrator/{jobId}/waarnemingen", UriKind.Relative));
            using var doc = JsonDocument.Parse(await result.Content.ReadAsStringAsync());
            if (!doc.RootElement.GetProperty("errored").GetBoolean())
            {
                waarnemingen = doc.RootElement.GetProperty("data").GetProperty("waarnemingen").Clone();
                break;
            }

            await Task.Delay(100);
        }

        waarnemingen.ValueKind.ShouldBe(JsonValueKind.Array);
        waarnemingen[0].GetProperty("id").GetGuid().ShouldBe(cachedId);
    }

    [Test]
    public async Task CreatedJobCanBeFetchedAndHasNoResultYet()
    {
        // The agents have no real model behind them here, so the job may be running or failed, but never completed.
        var request = new
        {
            minLat = 51.0,
            maxLat = 52.0,
            minLong = 5.0,
            maxLong = 6.0,
            from = "2026-01-01",
            to = "2026-01-31"
        };

        var create = await Client.PostAsJsonAsync(new Uri("/orchestrator", UriKind.Relative), request);

        create.EnsureSuccessStatusCode();
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        created.RootElement.GetProperty("errored").GetBoolean().ShouldBeFalse();
        Guid jobId = created.RootElement.GetProperty("jobId").GetGuid();

        var status = await Client.GetAsync(new Uri($"/orchestrator/{jobId}", UriKind.Relative));
        using var statusDoc = JsonDocument.Parse(await status.Content.ReadAsStringAsync());
        statusDoc.RootElement.GetProperty("errored").GetBoolean().ShouldBeFalse();

        var result = await Client.GetAsync(new Uri($"/orchestrator/{jobId}/waarnemingen", UriKind.Relative));
        using var resultDoc = JsonDocument.Parse(await result.Content.ReadAsStringAsync());
        resultDoc.RootElement.GetProperty("errored").GetBoolean().ShouldBeTrue();
    }
}
