using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Dataflow.ResultStore;
using Shouldly;

namespace Dataflow.IntegrationTests.Tests;

internal sealed class JsonExportModuleTests : IntegrationTestBase
{
    [Test]
    public async Task ExportReturnsStoredWaarnemingenAsJson()
    {
        Guid jobId = Guid.NewGuid();
        await WaarnemingResultStore.SetAsync(jobId, new MergeResult { Waarnemingen = [CreateWaarneming(Guid.NewGuid(), jobId)], Samenvoegingen = [] });

        var response = await Client.GetAsync(new Uri($"/Export/{jobId}?type=json", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");

        byte[] content = await response.Content.ReadAsByteArrayAsync();
        using JsonDocument document = Should.NotThrow(() => JsonDocument.Parse(content));
        JsonElement root = document.RootElement;
        root.ValueKind.ShouldBe(JsonValueKind.Array);
        root.GetArrayLength().ShouldBe(1);

        string[] expectedFields = ["Bron", "Naam soort", "Telonderwerp", "Laatst gewijzigd"];
        foreach (string field in expectedFields)
        {
            root[0].TryGetProperty(field, out _).ShouldBeTrue($"expected JSON property '{field}' was not found");
        }
    }

    [Test]
    public async Task ExportReturnsNotFoundForUnknownJob()
    {
        var response = await Client.GetAsync(new Uri($"/Export/{Guid.NewGuid()}?type=json", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ExportReturnsNotFoundForUnknownModule()
    {
        var response = await Client.GetAsync(new Uri($"/Export/{Guid.NewGuid()}?type=nope", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ModulesListsJsonModule()
    {
        var response = await Client.GetAsync(new Uri("/Modules", UriKind.Relative));

        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.ValueKind.ShouldBe(JsonValueKind.Array);
        bool found = false;
        foreach (JsonElement module in document.RootElement.EnumerateArray())
        {
            if (module.GetProperty("internalName").GetString() == "json")
                found = true;
        }
        found.ShouldBeTrue();
    }
}
