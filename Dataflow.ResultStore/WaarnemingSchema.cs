using System.Text.Json.Serialization.Metadata;
using System.ComponentModel;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.ResultStore;

public static class WaarnemingSchema
{
    // Internal fields the agent should not fill in.
    private static readonly HashSet<string> Excluded = ["Id", "JobId", "CreatedAt"];

    private static readonly Lazy<string> Schema = new(Build);

    public static string Json => Schema.Value;

    private static string Build()
    {
        var serializerOptions = new JsonSerializerOptions
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver()
        };

        var exporterOptions = new JsonSchemaExporterOptions
        {
            TransformSchemaNode = (context, schema) =>
            {
                // Property-level or type-level attribute provider
                ICustomAttributeProvider? provider = context.PropertyInfo is not null
                    ? context.PropertyInfo.AttributeProvider
                    : context.TypeInfo.Type;

                var description = provider?
                    .GetCustomAttributes(inherit: true)
                    .OfType<DescriptionAttribute>()
                    .FirstOrDefault()?.Description;

                if (description is not null && schema is JsonObject obj)
                    obj.Insert(0, "description", description);

                return schema;
            }
        };

        var root = serializerOptions
            .GetJsonSchemaAsNode(typeof(Waarneming), exporterOptions)
            .AsObject();

        // Strip the internal fields from "properties" and "required"
        if (root["properties"] is JsonObject props)
            foreach (var name in Excluded)
                props.Remove(name);

        if (root["required"] is JsonArray required)
            for (var i = required.Count - 1; i >= 0; i--)
                if (Excluded.Contains(required[i]!.GetValue<string>()))
                    required.RemoveAt(i);

        return root.ToJsonString(new JsonSerializerOptions
        {
            WriteIndented = true,
            // Keeps "Coördinaten", "geïdentificeerd" and apostrophes readable
            // instead of escaping them as \u00F6 / \u0027
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
    }
}
