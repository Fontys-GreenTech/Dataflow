using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.Api.ExportModules.Modules;

public class JsonModule : IExportModule
{
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter() }
    };

    public string DisplayName => "Json Module";
    public string InternalName => "json";
    public string ContentType => "application/json";

    public byte[] Export(IReadOnlyList<Waarneming> waarnemingen)
    {
        ArgumentNullException.ThrowIfNull(waarnemingen);

        return JsonSerializer.SerializeToUtf8Bytes(waarnemingen, Options);
    }
}
