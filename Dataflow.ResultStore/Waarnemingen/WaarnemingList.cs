using System.ComponentModel;
using System.Text.Json.Serialization;
using Dataflow.ResultStore.Serialization;

namespace Dataflow.ResultStore.Waarnemingen;

[Description("Een lijst van soortwaarnemingen uit NDFF/GBIF.")]
public sealed record WaarnemingList : IJsonSerializable<WaarnemingList>
{
    [JsonPropertyName("Waarnemingen")]
    [Description("De soortwaarnemingen in deze lijst.")]
    public IReadOnlyList<Waarnemingen.Waarneming> Waarnemingen { get; init; } = [];

    [JsonIgnore]
    public int Count => Waarnemingen.Count;
}
