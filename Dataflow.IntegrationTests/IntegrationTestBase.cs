using System;
using System.Net.Http;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.DependencyInjection;

namespace Dataflow.IntegrationTests;

internal abstract class IntegrationTestBase
{
    protected IntegrationWebApplicationFactory<Program> Factory { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;
    protected WaarnemingResultStore WaarnemingResultStore { get; private set; } = null!;

    [SetUp]
    public void SetUp()
    {
        Factory = new IntegrationWebApplicationFactory<Program>();
        Client = Factory.CreateClient();
        WaarnemingResultStore = Factory.Services.GetRequiredService<WaarnemingResultStore>();
    }

    [TearDown]
    public void TearDown()
    {
        Client.Dispose();
        Factory.Dispose();
    }

    protected static Waarneming CreateWaarneming(Guid id, Guid jobId)
    {
            return new Waarneming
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
    }
}
