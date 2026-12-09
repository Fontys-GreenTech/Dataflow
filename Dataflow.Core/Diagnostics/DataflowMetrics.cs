using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Options;

namespace Dataflow.Core.Diagnostics;

/// <summary>
/// Custom metrics for LLM token usage/cost and workflow execution.
/// Inject this as a singleton and call it from agents and workflow executors.
/// </summary>
/// <example>
/// <code>
/// using (var step = metrics.StartStep("invoice-export", "call-llm"))
/// {
///     try { ... }
///     catch { step.Fail(); throw; }
/// }
///
/// metrics.RecordTokenUsage("gpt-4o", agent: "formatter", workflow: "invoice-export", inputTokens: 1200, outputTokens: 350);
/// </code>
/// </example>
public sealed class DataflowMetrics
{
    public const string MeterName = "Dataflow.Core";

    private readonly LlmPricingOptions pricing;

    private readonly Counter<long> tokenUsage;
    private readonly Counter<double> tokenCost;
    private readonly Counter<long> unpricedTokens;

    private readonly Histogram<double> stepDuration;
    private readonly UpDownCounter<long> activeSteps;
    private readonly Counter<long> stepRetries;

    private readonly Histogram<double> workflowDuration;
    private readonly Histogram<long> workflowIterations;
    private readonly Counter<long> iterationLimitExceeded;

    public DataflowMetrics(IMeterFactory meterFactory, IOptions<LlmPricingOptions> pricing)
    {
        ArgumentNullException.ThrowIfNull(meterFactory);
        ArgumentNullException.ThrowIfNull(pricing);

        this.pricing = pricing.Value;

        // The meter is owned and disposed by the meter factory.
#pragma warning disable CA2000
        var meter = meterFactory.Create(MeterName);
#pragma warning restore CA2000

        tokenUsage = meter.CreateCounter<long>("dataflow.llm.token.usage", unit: "{token}",
            description: "LLM tokens used, by model, agent, workflow and token type (input/output)");
        tokenCost = meter.CreateCounter<double>("dataflow.llm.cost", unit: "{currency}",
            description: "Estimated LLM cost from Llm:Pricing, by model, agent, workflow and currency");
        unpricedTokens = meter.CreateCounter<long>("dataflow.llm.token.unpriced", unit: "{token}",
            description: "Tokens used by models that have no price in Llm:Pricing, so their cost is not counted");

        stepDuration = meter.CreateHistogram<double>("dataflow.workflow.step.duration", unit: "s",
            description: "Duration of a workflow step, by workflow, step and status",
            advice: new InstrumentAdvice<double>
            {
                HistogramBucketBoundaries = [0.01, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300],
            });
        activeSteps = meter.CreateUpDownCounter<long>("dataflow.workflow.step.active", unit: "{step}",
            description: "Workflow steps currently running. A value that stays up shows where a workflow is stuck");
        stepRetries = meter.CreateCounter<long>("dataflow.workflow.step.retries", unit: "{retry}",
            description: "Number of retries per workflow step");

        workflowDuration = meter.CreateHistogram<double>("dataflow.workflow.duration", unit: "s",
            description: "Total duration of a workflow run, by workflow and status",
            advice: new InstrumentAdvice<double>
            {
                HistogramBucketBoundaries = [0.1, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300, 600, 1800],
            });
        workflowIterations = meter.CreateHistogram<long>("dataflow.workflow.iterations", unit: "{iteration}",
            description: "Number of iterations (e.g. agent loops) a workflow run needed",
            advice: new InstrumentAdvice<long>
            {
                HistogramBucketBoundaries = [1, 2, 3, 5, 10, 20, 50, 100],
            });
        iterationLimitExceeded = meter.CreateCounter<long>("dataflow.workflow.iteration_limit.exceeded", unit: "{run}",
            description: "Workflow runs stopped because they hit their iteration limit (likely an endless loop)");
    }

    // ----- LLM -----

    /// <summary>
    /// Records tokens for one LLM call and, if the model has a price in <c>Llm:Pricing</c>, its cost.
    /// </summary>
    public void RecordTokenUsage(string model, string agent, string workflow, long inputTokens, long outputTokens)
    {
        var tags = new TagList
        {
            { "gen_ai.request.model", model },
            { "dataflow.agent", agent },
            { "dataflow.workflow", workflow },
        };

        AddTokens(tags, "input", inputTokens);
        AddTokens(tags, "output", outputTokens);

        if (pricing.Models.TryGetValue(model, out var price))
        {
            var cost = (inputTokens * price.InputPerMillionTokens / 1_000_000d)
                       + (outputTokens * price.OutputPerMillionTokens / 1_000_000d);

            var costTags = tags;
            costTags.Add("currency", pricing.Currency);
            tokenCost.Add(cost, costTags);
        }
        else
        {
            unpricedTokens.Add(inputTokens + outputTokens, tags);
        }
    }

    private void AddTokens(TagList tags, string tokenType, long tokens)
    {
        if (tokens <= 0)
        {
            return;
        }

        tags.Add("gen_ai.token.type", tokenType);
        tokenUsage.Add(tokens, tags);
    }

    // ----- Workflow steps -----

    /// <summary>
    /// Starts timing a workflow step. Dispose the result when the step ends;
    /// call <see cref="WorkflowStepTimer.Fail"/> first if it failed.
    /// </summary>
    public WorkflowStepTimer StartStep(string workflow, string step) => new(this, workflow, step);

    public void RecordStepRetry(string workflow, string step) =>
        stepRetries.Add(1, new TagList
        {
            { "dataflow.workflow", workflow },
            { "dataflow.workflow.step", step },
        });

    // ----- Workflow runs -----

    /// <summary>
    /// Records a finished workflow run. Use status values like "success", "failed" or "iteration_limit".
    /// </summary>
    public void RecordWorkflowRun(string workflow, string status, TimeSpan duration, int iterations)
    {
        var tags = new TagList
        {
            { "dataflow.workflow", workflow },
            { "dataflow.workflow.status", status },
        };

        workflowDuration.Record(duration.TotalSeconds, tags);
        workflowIterations.Record(iterations, tags);
    }

    /// <summary>
    /// Call when a workflow is stopped because it reached its maximum number of iterations.
    /// </summary>
    public void RecordIterationLimitExceeded(string workflow) =>
        iterationLimitExceeded.Add(1, new KeyValuePair<string, object?>("dataflow.workflow", workflow));

    internal void StepStarted(TagList tags) => activeSteps.Add(1, tags);

    internal void StepEnded(TagList tags, TimeSpan duration, bool failed)
    {
        activeSteps.Add(-1, tags);

        tags.Add("dataflow.workflow.step.status", failed ? "failed" : "success");
        stepDuration.Record(duration.TotalSeconds, tags);
    }
}

/// <summary>
/// Times one workflow step and tracks it as active until disposed. Created by <see cref="DataflowMetrics.StartStep"/>.
/// </summary>
public sealed class WorkflowStepTimer : IDisposable
{
    private readonly DataflowMetrics metrics;
    private readonly TagList tags;
    private readonly long startTimestamp;
    private bool failed;
    private bool disposed;

    internal WorkflowStepTimer(DataflowMetrics metrics, string workflow, string step)
    {
        this.metrics = metrics;
        tags = new TagList
        {
            { "dataflow.workflow", workflow },
            { "dataflow.workflow.step", step },
        };
        startTimestamp = Stopwatch.GetTimestamp();
        metrics.StepStarted(tags);
    }

    /// <summary>Marks the step as failed; it is recorded with status "failed" when disposed.</summary>
    public void Fail() => failed = true;

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        metrics.StepEnded(tags, Stopwatch.GetElapsedTime(startTimestamp), failed);
    }
}
