using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dataflow.Core.Agents;
using Dataflow.ResultStore.Waarnemingen;
namespace Dataflow.Core.Tests.Agents;

[TestFixture]
public class StaticValidatorTests
{
    // ── Test data ───────────────────────────────────────────────

    // Every checked field is filled, so that every field can be mutated meaningfully.
    private static Waarneming Create(string bronId = "1") => new()
    {
        Id = Guid.NewGuid(),
        JobId = Guid.NewGuid(),
        CreatedAt = DateTimeOffset.UtcNow,
        Bron = "GBIF",
        BronId = bronId,
        Bronhouder = "Stichting Observation International",
        Soortgroep = "Vaatplanten",
        NaamSoort = "Venijnboom",
        Rijk = "Plantae",
        Stam = "Tracheophyta",
        Klasse = "Pinopsida",
        Orde = "Pinales",
        Familie = "Taxaceae",
        Geslacht = "Taxus",
        Soort = "Taxus baccata",
        Coordinaten = new Coordinaten(5.039875, 51.571453),
        VervagingMeters = 9,
        Coordinatenstelsel = "WGS84",
        Gemeentegebied = "Tilburg",
        Verblijfplaats = "Wandelbos, Tilburg",
        Biotoop = "unknown",
        Substraat = "Onbekend",
        ObservatieDatum = new DateOnly(2026, 1, 24),
        Telonderwerp = "Individu",
        Aantal = 1,
        Telmethode = "Onbekend",
        Protocol = "unknown",
        Waarnemingstype = "Human Observation",
        Stadium = "Vegetatief",
        Sekse = "Onbekend",
        Gedrag = "Onbekend",
        Doodsoorzaak = "Niet van toepassing",
        Oorsprong = "Onbekend",
        Beleidsstatus = "LC",
        Determinatiemethode = "Onbekend",
        ZoekOfVangmethode = "Onbekend",
        Apparatuur = "Onbekend",
        ValidatiestatusDeterminatie = "Approved | Automated",
        LaatstGewijzigd = new DateTimeOffset(2026, 1, 24, 13, 20, 0, TimeSpan.Zero),
    };

    private static List<string> Validate(Waarneming[] input, params Waarneming[] response)
        => StaticValidator.ValidateResponse([.. input], [.. response]);

    // ── Happy path ──────────────────────────────────────────────

    [Test]
    public void Empty_input_and_response_gives_no_mistakes()
        => Assert.That(Validate([]), Is.Empty);

    [Test]
    public void Unchanged_records_are_valid_in_any_order()
    {
        var a = Create("1");
        var b = Create("2") with { NaamSoort = "Hulst" };

        Assert.That(Validate([a, b], b, a), Is.Empty);
    }

    [Test]
    public void Internal_fields_are_ignored()
    {
        var source = Create();
        var response = source with
        {
            Id = Guid.NewGuid(),
            JobId = Guid.NewGuid(),
            CreatedAt = source.CreatedAt.AddYears(1),
        };

        Assert.That(Validate([source], response), Is.Empty);
    }

    // ── Field comparison ────────────────────────────────────────

    private static readonly Dictionary<string, Func<Waarneming, Waarneming>> Mutations = new()
    {
        ["Bron"] = w => w with { Bron = "NDFF" },
        ["Bronhouder"] = w => w with { Bronhouder = "x" },
        ["Soortgroep"] = w => w with { Soortgroep = "x" },
        ["NaamSoort"] = w => w with { NaamSoort = "x" },
        ["Rijk"] = w => w with { Rijk = "x" },
        ["Stam"] = w => w with { Stam = "x" },
        ["Klasse"] = w => w with { Klasse = "x" },
        ["Orde"] = w => w with { Orde = "x" },
        ["Familie"] = w => w with { Familie = "x" },
        ["Geslacht"] = w => w with { Geslacht = "x" },
        ["Soort"] = w => w with { Soort = "x" },
        ["Coordinaten"] = w => w with { Coordinaten = new Coordinaten(51.571453, 5.039875) },
        ["VervagingMeters"] = w => w with { VervagingMeters = 10 },
        ["Coordinatenstelsel"] = w => w with { Coordinatenstelsel = "x" },
        ["Gemeentegebied"] = w => w with { Gemeentegebied = "x" },
        ["Verblijfplaats"] = w => w with { Verblijfplaats = "x" },
        ["Biotoop"] = w => w with { Biotoop = "x" },
        ["Substraat"] = w => w with { Substraat = "x" },
        ["ObservatieDatum"] = w => w with { ObservatieDatum = w.ObservatieDatum.AddDays(1) },
        ["Telonderwerp"] = w => w with { Telonderwerp = "x" },
        ["Aantal"] = w => w with { Aantal = 2 },
        ["Telmethode"] = w => w with { Telmethode = "x" },
        ["Protocol"] = w => w with { Protocol = "x" },
        ["Waarnemingstype"] = w => w with { Waarnemingstype = "x" },
        ["Stadium"] = w => w with { Stadium = "x" },
        ["Sekse"] = w => w with { Sekse = "x" },
        ["Gedrag"] = w => w with { Gedrag = "x" },
        ["Doodsoorzaak"] = w => w with { Doodsoorzaak = "x" },
        ["Oorsprong"] = w => w with { Oorsprong = "x" },
        ["Beleidsstatus"] = w => w with { Beleidsstatus = "x" },
        ["Determinatiemethode"] = w => w with { Determinatiemethode = "x" },
        ["ZoekOfVangmethode"] = w => w with { ZoekOfVangmethode = "x" },
        ["Apparatuur"] = w => w with { Apparatuur = "x" },
        ["ValidatiestatusDeterminatie"] = w => w with { ValidatiestatusDeterminatie = "x" },
        ["LaatstGewijzigd"] = w => w with { LaatstGewijzigd = w.LaatstGewijzigd!.Value.AddMinutes(1) },
    };

    private static IEnumerable<string> FieldNames => Mutations.Keys;

    [TestCaseSource(nameof(FieldNames))]
    public void Changed_field_is_reported(string field)
    {
        var source = Create();

        var mistakes = Validate([source], Mutations[field](source));

        Assert.That(mistakes, Has.Count.EqualTo(1).And.One.StartsWith($"1: {field} = "));
    }

    [Test]
    public void Every_checked_property_has_a_mutation_case()
    {
        string[] skipped = ["Id", "JobId", "CreatedAt", "BronId"];
        var expected = typeof(Waarneming)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.Name)
            .Except(skipped);

        Assert.That(Mutations.Keys, Is.EquivalentTo(expected));
    }

    [Test]
    public void Strings_are_compared_ignoring_case_and_surrounding_whitespace()
    {
        var source = Create() with { NaamSoort = " Venijnboom " };

        Assert.That(Validate([source], source with { NaamSoort = "VENIJNBOOM" }), Is.Empty);
    }

    [TestCase(null, "")]
    [TestCase("", null)]
    [TestCase(null, "   ")]
    public void Null_empty_and_whitespace_are_equivalent(string? sourceValue, string? responseValue)
    {
        var source = Create() with { Biotoop = sourceValue };

        Assert.That(Validate([source], source with { Biotoop = responseValue }), Is.Empty);
    }

    [Test]
    public void Dropping_a_value_is_reported()
    {
        var source = Create();

        var mistakes = Validate([source], source with { Aantal = null });

        Assert.That(mistakes, Is.EqualTo(new[] { "1: Aantal = 'null' not valid for [1]" }));
    }

    [Test]
    public void Inventing_a_value_is_reported()
    {
        var source = Create() with { Aantal = null };

        var mistakes = Validate([source], source with { Aantal = 1 });

        Assert.That(mistakes, Is.EqualTo(new[] { "1: Aantal = '1' not valid for [null]" }));
    }

    [Test]
    public void Same_instant_in_another_offset_is_valid()
    {
        var source = Create();
        var response = source with
        {
            LaatstGewijzigd = source.LaatstGewijzigd!.Value.ToOffset(TimeSpan.FromHours(1)),
        };

        Assert.That(Validate([source], response), Is.Empty);
    }

    // ── Merged records ──────────────────────────────────────────

    [TestCase("1|2")]
    [TestCase(" 2 | 1 ")]
    [TestCase("1||2|")]
    [TestCase("1|1|2")]
    public void Merged_BronId_is_split_trimmed_and_deduplicated(string bronId)
    {
        var a = Create("1");

        Assert.That(Validate([a, Create("2")], a with { BronId = bronId }), Is.Empty);
    }

    [Test]
    public void Merged_record_may_take_each_field_from_a_different_source()
    {
        var a = Create("1") with { Aantal = 3 };
        var b = Create("2") with { Stadium = "Bloeiend" };
        var merged = a with { BronId = "1|2", Stadium = "Bloeiend" };

        Assert.That(Validate([a, b], merged), Is.Empty);
    }

    [Test]
    public void Merged_record_may_keep_the_only_non_empty_value()
    {
        var a = Create("1") with { Aantal = null };
        var b = Create("2");

        Assert.That(Validate([a, b], b with { BronId = "1|2" }), Is.Empty);
    }

    [Test]
    public void Merged_record_may_not_be_empty_if_any_source_has_a_value()
    {
        var a = Create("1") with { Aantal = null };
        var b = Create("2");

        var mistakes = Validate([a, b], a with { BronId = "1|2" });

        Assert.That(mistakes, Is.EqualTo(new[] { "1|2: Aantal = 'null' not valid for [null; 1]" }));
    }

    [Test]
    public void Merged_record_may_not_combine_or_calculate_values()
    {
        var a = Create("1");
        var b = Create("2") with { Aantal = 2 };

        var mistakes = Validate([a, b], a with { BronId = "1|2", Aantal = 3 });

        Assert.That(mistakes, Is.EqualTo(new[] { "1|2: Aantal = '3' not valid for [1; 2]" }));
    }

    // ── BronId bookkeeping ──────────────────────────────────────

    [Test]
    public void Missing_input_record_is_reported()
    {
        var a = Create("1");

        var mistakes = Validate([a, Create("2")], a);

        Assert.That(mistakes, Is.EqualTo(new[] { "Input BronId '2' is missing from the response" }));
    }

    [Test]
    public void Empty_response_reports_every_input_record()
        => Assert.That(Validate([Create("1"), Create("2")]), Has.Count.EqualTo(2));

    [Test]
    public void BronId_used_in_two_records_is_reported()
    {
        var a = Create("1");

        var mistakes = Validate([a], a, a);

        Assert.That(mistakes, Is.EqualTo(new[] { "1: BronId '1' used more than once" }));
    }

    [Test]
    public void Unknown_BronId_in_merge_is_reported_and_known_sources_are_still_checked()
    {
        var a = Create("1");

        var mistakes = Validate([a], a with { BronId = "1|99", Aantal = 5 });

        Assert.That(mistakes, Is.EquivalentTo(new[]
        {
            "1|99: unknown BronId '99'",
            "1|99: Aantal = '5' not valid for [1]",
        }));
    }

    [TestCase("")]
    [TestCase(" | ")]
    public void BronId_without_any_id_is_reported(string bronId)
    {
        var a = Create("1");

        var mistakes = Validate([a], a, a with { BronId = bronId });

        Assert.That(mistakes, Is.EqualTo(new[] { $"{bronId}: no source records found" }));
    }

    [Test]
    public void Duplicate_BronId_in_input_throws()
    {
        // Documents current behaviour: ToDictionary throws, even if Bron differs.
        var gbif = Create("1");
        var ndff = gbif with { Bron = "NDFF" };

        Assert.That(() => Validate([gbif, ndff], gbif), Throws.ArgumentException);
    }
}
