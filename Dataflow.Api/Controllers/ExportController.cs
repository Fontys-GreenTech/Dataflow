using System;
using System.Collections.Generic;
using System.Linq;
using Dataflow.Api.ExportModules;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarneming;
using Microsoft.AspNetCore.Mvc;

namespace Dataflow.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ExportController : ControllerBase
{
    private readonly IEnumerable<IExportModule> _modules;

    public ExportController(IEnumerable<IExportModule> modules) => _modules = modules;

    [HttpGet("~/Modules")]
    public IActionResult GetModules()
    {
        var result = _modules.Select(m => new
        {
            m.DisplayName,
            m.InternalName
        }
        );
        return Ok(result);
    }

    [HttpGet("{JobId}")]
    public IActionResult GetModule([FromQuery] string type, int jobId)
    {
        IExportModule? module = _modules.FirstOrDefault(m => m.InternalName == type);

        if (module is null)
        {
            return NotFound($"Export module '{type}' not found.");
        }

        //todo:Link JobId
        List<Waarneming> waarnemingen = new List<Waarneming>();//GetWaarnemingen(jobId);

        waarnemingen.Add(new Waarneming
        {
            // Internal Fields
            Id = Guid.NewGuid(),
            JobId = Guid.NewGuid(),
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
            Coordinaten = new Coordinaten(5.039875, 51.571453),
            VervagingMeters = 9,
            Coordinatenstelsel = "WGS84",
            Gemeentegebied = "Tilburg",
            Verblijfplaats = "Wandelbos, Tilburg",
            Biotoop = "Parklandschap",
            Substraat = "Bodem",

            // Waarneming zelf
            ObservatieDatum = new DateOnly(2026, 1, 24),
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
            LaatstGewijzigd = new DateTimeOffset(
                2026, 1, 24, 13, 20, 0, TimeSpan.Zero)
        });
        byte[] resultaat = module.Export(waarnemingen);

        return File(resultaat, module.ContentType);
    }
}
