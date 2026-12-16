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
        var waarneming = new Waarneming
        {
            // Internal Fields
            Id = id,
            JobId = jobId,
            CreatedAt = DateTimeOffset.UtcNow,

            // Herkomst
            Bron = "GBIF",
            BronId = "6150302819",
            Bronhouder = "Stichting Observation International",

            // Taxonomie
            Soortgroep = "Vaatplanten",
            NaamSoort = "Venijnboom",
            Rijk = "Plantae",
            Stam = "Tracheophyta",
            Klasse = "Pinopsida",
            Orde = "Pinales",
            Familie = "Taxaceae",
            Geslacht = "Taxus",
            Soort = "Taxus baccata",

            // Locatie
            Coordinaten = new Coordinaten(5.039875,
                51.571453
            ),
            VervagingMeters = 9,
            Coordinatenstelsel = "WGS84",
            Gemeentegebied = "Tilburg",
            Verblijfplaats = "Wandelbos, Tilburg",
            Biotoop = "Parklandschap",
            Substraat = "Bodem",

            // Waarneming zelf
            ObservatieDatum = new DateOnly(2026,
                1,
                24
            ),
            Telonderwerp = "Individu",
            Aantal = 1,
            Telmethode = "Onbekend",
            Protocol = "unknown",
            Waarnemingstype = "Human Observation",

            // Biologische kenmerken
            Stadium = "Vegetatief",
            Sekse = "Onbekend",
            Gedrag = "Onbekend",
            Doodsoorzaak = "Niet van toepassing",
            Oorsprong = "Inheems",
            Beleidsstatus = "LC",

            // Methode & validatie
            Determinatiemethode = "Visueel",
            ZoekOfVangmethode = "Visuele waarneming",
            Apparatuur = "Geen",
            ValidatiestatusDeterminatie = "Approved | Automated",
            LaatstGewijzigd = new DateTimeOffset(2026,
                1,
                24,
                13,
                20,
                0,
                TimeSpan.Zero
            ),
        };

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
