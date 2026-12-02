using System;
using System.Text.Json;
using System.Threading.Tasks;
using Dataflow.ResultStore;
using Shouldly;

namespace Dataflow.IntegrationTests.Tests;

internal sealed class JsonExportModuleTests : IntegrationTestBase
{
    [Test]
    public async Task ExportTest()
    {
        var response = await Client.GetAsync(new Uri($"/Export/1?type=json", UriKind.Relative));

        // Assert
        response.EnsureSuccessStatusCode();
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");

        byte[] content = await response.Content.ReadAsByteArrayAsync();
        content.Length.ShouldBeGreaterThan(0);

        // Verify the content is valid JSON
        using JsonDocument document = Should.NotThrow(() => JsonDocument.Parse(content));
        JsonElement root = document.RootElement;
        root.ValueKind.ShouldBe(JsonValueKind.Array);
        root.GetArrayLength().ShouldBeGreaterThan(0);

        // Verify the expected fields exist on every item in the array
        string[] expectedFields =
        {
            "Bron",
            "Naam soort",
            "Telonderwerp",
            "Laatst gewijzigd"
        };
        int index = 0;
        foreach (JsonElement item in root.EnumerateArray())
        {
            item.ValueKind.ShouldBe(JsonValueKind.Object, $"Item {index} is not a JSON object");

            foreach (string field in expectedFields)
            {
                item.TryGetProperty(field, out _)
                    .ShouldBeTrue($"Item {index}: expected JSON property '{field}' was not found");
            }

            index++;
        }
    }
}
