using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.Core.Agents;

public static class StaticValidator
{
    // Internal fields are skipped, and so is BronId because it's the lookup key
    private static readonly PropertyInfo[] FieldsToCheck = typeof(Waarneming)
        .GetProperties(BindingFlags.Public|BindingFlags.Instance)
        .Where(p => p.Name is not (nameof(Waarneming.Id)
            or nameof(Waarneming.JobId)
            or nameof(Waarneming.CreatedAt)
            or nameof(Waarneming.BronId))
        )
        .ToArray();

    private static bool IsEmpty(object? value) => value is null || value is string s && string.IsNullOrWhiteSpace(s);

    private static bool Contains(object? value, List<object?> sourceValues)
    {
        if (IsEmpty(value)) return sourceValues.All(IsEmpty);

        return value is string text
            ? sourceValues.OfType<string>()
                .Any(s =>
                    string.Equals(s.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase)
                )
            : sourceValues.Contains(value);
    }

    private static string[] Split(string? tekst)
        => tekst?.Split('|', StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
            ?? [];

    public static List<string> ValidateResponse(List<Waarneming> input, List<Waarneming> response)
    {
        var waarnemingen = input.ToDictionary(w => w.BronId);
        var used = new HashSet<string>();
        var mistakes = new List<string>();

        foreach (var waarneming in response)
        {
            var sources = new List<Waarneming>();

            foreach (var id in Split(waarneming.BronId).Distinct())
            {
                if (!waarnemingen.TryGetValue(id, out var origineel))
                {
                    mistakes.Add($"{waarneming.BronId}: unknown BronId '{id}'");
                    continue;
                }

                sources.Add(origineel);

                if (!used.Add(id)) mistakes.Add($"{waarneming.BronId}: BronId '{id}' used more than once");
            }

            if (sources.Count == 0)
            {
                mistakes.Add($"{waarneming.BronId}: no source records found");
                continue;
            }

            foreach (var field in FieldsToCheck)
            {
                var value = field.GetValue(waarneming);
                var sourceValues = sources.Select(field.GetValue).ToList();

                if (!Contains(value, sourceValues))
                {
                    mistakes.Add($"{waarneming.BronId}: {field.Name} = '{value ?? "null"}' " +
                        $"not valid for [{string.Join("; ", sourceValues.Select(v => v ?? "null"))}]"
                    );
                }
            }
        }

        foreach (var id in waarnemingen.Keys.Where(id => !used.Contains(id)))
            mistakes.Add($"Input BronId '{id}' is missing from the response");

        return mistakes;
    }
}
