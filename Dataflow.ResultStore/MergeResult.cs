using System.ComponentModel;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.ResultStore;

[Description("Resultaat van het samenvoegen van overlappende waarnemingen uit verschillende bronnen.")]
public sealed record MergeResult
{
    [Description("Alle uitvoerrecords: samengevoegde waarnemingen en waarnemingen zonder match, ongewijzigd.")]
    public required IReadOnlyList<Waarneming> Waarnemingen { get; init; }

    [Description("Eén item per groep records die is samengevoegd. Leeg als er niets is samengevoegd.")]
    public required IReadOnlyList<Samenvoeging> Samenvoegingen { get; init; }
}

[Description("Verslag van één samenvoeging van twee of meer records tot één waarneming.")]
public sealed record Samenvoeging
{
    [Description("De samengevoegde records in de vorm 'Bron:Bron ID'. Bijv. ['GBIF:6150302819', 'NDFF:12345'].")]
    public required IReadOnlyList<string> Bronnen { get; init; }

    [Description("Namen van velden die leeg waren in het ene record en zijn aangevuld uit een ander. Bijv. ['Bronhouder', 'Stadium'].")]
    public required IReadOnlyList<string> Aangevuld { get; init; }

    [Description("Velden waarbij de bronnen elkaar tegenspraken en er een waarde is gekozen.")]
    public required IReadOnlyList<Conflict> Conflicten { get; init; }
}

[Description("Een veld waarvoor de bronnen verschillende waarden hadden.")]
public sealed record Conflict
{
    [Description("Naam van het veld, zoals in het schema. Bijv. 'Aantal'.")]
    public required string Veld { get; init; }

    [Description("De waarde per bron zoals die in de invoer stond.")]
    public required IReadOnlyList<BronWaarde> Waarden { get; init; }

    [Description("De waarde die in het samengevoegde record is gebruikt.")]
    public required string Gekozen { get; init; }

    [Description("Korte reden voor de keuze. Bijv. 'Nauwkeurigere locatie (kleinste vervaging)'.")]
    public required string Reden { get; init; }
}

[Description("Een waarde afkomstig van één bron.")]
public sealed record BronWaarde
{
    [Description("Naam van de bron. Bijv. 'GBIF'.")]
    public required string Bron { get; init; }

    [Description("De waarde als tekst. Null als de bron geen waarde had.")]
    public string? Waarde { get; init; }
}
