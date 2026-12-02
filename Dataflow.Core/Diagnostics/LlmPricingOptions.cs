using System;
using System.Collections.Generic;

namespace Dataflow.Core.Diagnostics;

/// <summary>
/// Prices used to turn token usage into cost, from the <c>Llm:Pricing</c> config section.
/// </summary>
public sealed class LlmPricingOptions
{
    public const string SectionName = "Llm:Pricing";

    /// <summary>Currency the prices are in; added as a tag on the cost metric.</summary>
    public string Currency { get; set; } = "EUR";

    /// <summary>Price per model, keyed by model name exactly as passed to <see cref="DataflowMetrics.RecordTokenUsage"/>.</summary>
    public Dictionary<string, ModelPrice> Models { get; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class ModelPrice
{
    public double InputPerMillionTokens { get; set; }

    public double OutputPerMillionTokens { get; set; }
}
