# LLM and workflow metrics

`DataflowMetrics` (in `Dataflow.Core.Diagnostics`) records the token usage, cost and workflow-execution metrics of agents and workflow executors. It's exported through OpenTelemetry together with the logs and traces, so the values end up in Seq.

- **Meter name:** `Dataflow.Core`, which the API's `AddMeter("Dataflow*")` already picks up.
- **Registered as:** a singleton, in `AddDataflowCore`. You don't need any setup beyond injecting it.

## Contents

- [Quick start](#quick-start)
- [Token usage and cost](#token-usage-and-cost)
- [Workflow steps](#workflow-steps)
- [Retries](#retries)
- [Workflow runs and iteration limits](#workflow-runs-and-iteration-limits)
- [Full example: an agent loop](#full-example-an-agent-loop)
- [Metric reference](#metric-reference)
- [Naming and tag guidelines](#naming-and-tag-guidelines)
- [Testing](#testing)

## Quick start

Inject `DataflowMetrics` wherever you call an LLM or run a workflow step:

```csharp
using Dataflow.Core.Diagnostics;

public sealed class SummaryAgent(IChatClient chatClient, DataflowMetrics metrics)
{
    public async Task<string> SummarizeAsync(string text, CancellationToken cancellationToken)
    {
        using var step = metrics.StartStep(workflow: "document-summary", step: "summarize");

        try
        {
            var response = await chatClient.GetResponseAsync(text, cancellationToken: cancellationToken);

            metrics.RecordTokenUsage(
                model: "gpt-4o",
                agent: "summary-agent",
                workflow: "document-summary",
                inputTokens: response.Usage?.InputTokenCount ?? 0,
                outputTokens: response.Usage?.OutputTokenCount ?? 0);

            return response.Text;
        }
        catch
        {
            step.Fail();
            throw;
        }
    }
}
```

`IChatClient` here is from `Microsoft.Extensions.AI` and is only used as an example. `DataflowMetrics` doesn't depend on any LLM library: you pass in the numbers yourself.

## Token usage and cost

```csharp
void RecordTokenUsage(string model, string agent, string workflow, long inputTokens, long outputTokens)
```

Call this once per LLM call, after the response has come back, with the token counts the provider reports.

| Parameter | Meaning |
|---|---|
| `model` | The model name. It must match a key in `Llm:Pricing:Models` for cost to be calculated (case-insensitive). |
| `agent` | Which agent made the call, e.g. `"formatter"`. |
| `workflow` | Which workflow the call belongs to, e.g. `"invoice-export"`. |
| `inputTokens` | Prompt tokens. A value of `0` or less is not recorded. |
| `outputTokens` | Completion tokens. A value of `0` or less is not recorded. |

**What it records:**

1. **Tokens:** `dataflow.llm.token.usage`, recorded once for input and once for output, with the token type in the `gen_ai.token.type` tag.
2. **If the model has a price:** the cost in `dataflow.llm.cost`, calculated as:
   ```
   cost = inputTokens  × InputPerMillionTokens  / 1,000,000
        + outputTokens × OutputPerMillionTokens / 1,000,000
   ```
3. **If the model has no price:** the total tokens in `dataflow.llm.token.unpriced`. Nothing is recorded as cost, so a missing price shows up as unpriced tokens instead of as cost 0. Check this metric after adding a new model.

### Configuring prices

Prices come from the `Llm:Pricing` section in `appsettings*.json`:

```json
"Llm": {
  "Pricing": {
    "Currency": "USD",
    "Models": {
      "gpt-4o": {
        "InputPerMillionTokens": 2.5,
        "OutputPerMillionTokens": 10.0
      },
      "gpt-4o-mini": {
        "InputPerMillionTokens": 0.15,
        "OutputPerMillionTokens": 0.6
      }
    }
  }
}
```

- **`Currency`:** added as the `currency` tag on the cost metric. If it's not set, the default is `EUR`. Put all prices in one currency.
- **`Models`:** keyed by model name, exactly as you pass it to `RecordTokenUsage`.
- **Keep prices current:** they're your own estimate and are not fetched from the provider, so update them when the provider changes its prices.
- **No colons in model names:** a `:` in a JSON key is read as a nested config section. If a model name has one, map it to a name without a colon before calling `RecordTokenUsage`.

## Workflow steps

```csharp
WorkflowStepTimer StartStep(string workflow, string step)
```

`StartStep` starts timing one step of a workflow. Dispose the result when the step ends, which is easiest with `using`:

```csharp
using (var step = metrics.StartStep("invoice-export", "load-input"))
{
    try
    {
        await LoadInputAsync(cancellationToken);
    }
    catch
    {
        step.Fail();   // recorded with status "failed" instead of "success"
        throw;
    }
}
```

**What it records:**

- **While the step runs:** `dataflow.workflow.step.active` goes up by 1, and back down when the timer is disposed. If the value stays above 0 for a step, that step is stuck or hanging.
- **When disposed:** the elapsed time in `dataflow.workflow.step.duration`, with `dataflow.workflow.step.status` set to `success`, or `failed` if `Fail()` was called.

**Rules:**

- **Always dispose the timer.** If you don't, the step counts as active forever and its duration is never recorded. Use `using`.
- **Call `Fail()` before disposing,** usually in a `catch` block. Calling it after disposing has no effect.
- **Disposing twice is safe:** the second call does nothing.
- **Nested steps work:** each step is timed on its own, so a parent step's duration includes its child steps.

## Retries

```csharp
void RecordStepRetry(string workflow, string step)
```

Call this every time a step is **retried**: not for the first attempt, only for each extra attempt.

```csharp
for (var attempt = 1; ; attempt++)
{
    using var step = metrics.StartStep("invoice-export", "call-llm");
    try
    {
        return await CallLlmAsync(cancellationToken);
    }
    catch (HttpRequestException) when (attempt < MaxAttempts)
    {
        step.Fail();
        metrics.RecordStepRetry("invoice-export", "call-llm");
        await Task.Delay(BackoffFor(attempt), cancellationToken);
    }
}
```

**With Polly / `Microsoft.Extensions.Resilience`:** record the retry in the `OnRetry` callback:

```csharp
new RetryStrategyOptions
{
    OnRetry = _ =>
    {
        metrics.RecordStepRetry("invoice-export", "call-llm");
        return ValueTask.CompletedTask;
    },
};
```

## Workflow runs and iteration limits

```csharp
void RecordWorkflowRun(string workflow, string status, TimeSpan duration, int iterations)
void RecordIterationLimitExceeded(string workflow)
```

Call `RecordWorkflowRun` **once, when a workflow run has finished**, whether it succeeded or not.

| Parameter | Meaning |
|---|---|
| `workflow` | Workflow name. Use the same value as in `StartStep`. |
| `status` | How the run ended. Use a small fixed set, such as `"success"`, `"failed"`, `"cancelled"` or `"iteration_limit"`. |
| `duration` | Total time of the run. Use `Stopwatch.GetElapsedTime(start)`. |
| `iterations` | How many loop iterations the run needed (e.g. agent ↔ tool round trips). Use `1` for workflows without a loop. |

Call `RecordIterationLimitExceeded` when a run is **stopped** because it hit its maximum number of iterations. That usually means an endless loop: the agent keeps calling tools without reaching an answer. Also call `RecordWorkflowRun` with status `"iteration_limit"` for that run, so its duration and iteration count are recorded too.

## Full example: an agent loop

```csharp
public sealed class InvoiceExportWorkflow(IChatClient chatClient, DataflowMetrics metrics)
{
    private const string Workflow = "invoice-export";
    private const int MaxIterations = 10;

    public async Task<string?> RunAsync(string input, CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        var iterations = 0;

        try
        {
            while (true)
            {
                iterations++;

                if (iterations > MaxIterations)
                {
                    metrics.RecordIterationLimitExceeded(Workflow);
                    metrics.RecordWorkflowRun(Workflow, "iteration_limit", Stopwatch.GetElapsedTime(start), iterations - 1);
                    return null;
                }

                ChatResponse response;
                using (var step = metrics.StartStep(Workflow, "call-llm"))
                {
                    try
                    {
                        response = await chatClient.GetResponseAsync(input, cancellationToken: cancellationToken);
                    }
                    catch
                    {
                        step.Fail();
                        throw;
                    }
                }

                metrics.RecordTokenUsage(
                    model: "gpt-4o",
                    agent: "invoice-agent",
                    workflow: Workflow,
                    inputTokens: response.Usage?.InputTokenCount ?? 0,
                    outputTokens: response.Usage?.OutputTokenCount ?? 0);

                if (IsFinalAnswer(response))
                {
                    metrics.RecordWorkflowRun(Workflow, "success", Stopwatch.GetElapsedTime(start), iterations);
                    return response.Text;
                }

                using (metrics.StartStep(Workflow, "run-tools"))
                {
                    input = await RunToolsAsync(response, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            metrics.RecordWorkflowRun(Workflow, "cancelled", Stopwatch.GetElapsedTime(start), iterations);
            throw;
        }
        catch
        {
            metrics.RecordWorkflowRun(Workflow, "failed", Stopwatch.GetElapsedTime(start), iterations);
            throw;
        }
    }
}
```

`TestTraceGenerator` (`Dataflow.Monitoring.Generators/TestTraceGenerator.cs`) uses every function as well, with fake data. Start the API with `--generate-telemetry` (or the `http (generate telemetry)` launch profile) to see all metrics in Seq without real LLM calls:

```bash
dotnet run --project Dataflow.Api -- --generate-telemetry
```

## Metric reference

| Metric | Type | Unit | Tags | Recorded by |
|---|---|---|---|---|
| `dataflow.llm.token.usage` | Counter | `{token}` | `gen_ai.request.model`, `dataflow.agent`, `dataflow.workflow`, `gen_ai.token.type` (`input`/`output`) | `RecordTokenUsage` |
| `dataflow.llm.cost` | Counter | `{currency}` | `gen_ai.request.model`, `dataflow.agent`, `dataflow.workflow`, `currency` | `RecordTokenUsage` (priced models) |
| `dataflow.llm.token.unpriced` | Counter | `{token}` | `gen_ai.request.model`, `dataflow.agent`, `dataflow.workflow` | `RecordTokenUsage` (unpriced models) |
| `dataflow.workflow.step.duration` | Histogram | `s` | `dataflow.workflow`, `dataflow.workflow.step`, `dataflow.workflow.step.status` | `StartStep` → dispose |
| `dataflow.workflow.step.active` | UpDownCounter | `{step}` | `dataflow.workflow`, `dataflow.workflow.step` | `StartStep` / dispose |
| `dataflow.workflow.step.retries` | Counter | `{retry}` | `dataflow.workflow`, `dataflow.workflow.step` | `RecordStepRetry` |
| `dataflow.workflow.duration` | Histogram | `s` | `dataflow.workflow`, `dataflow.workflow.status` | `RecordWorkflowRun` |
| `dataflow.workflow.iterations` | Histogram | `{iteration}` | `dataflow.workflow`, `dataflow.workflow.status` | `RecordWorkflowRun` |
| `dataflow.workflow.iteration_limit.exceeded` | Counter | `{run}` | `dataflow.workflow` | `RecordIterationLimitExceeded` |

**Histogram buckets (seconds or iterations):**

- **Step duration:** 0.01, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300.
- **Workflow duration:** 0.1, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300, 600, 1800.
- **Iterations:** 1, 2, 3, 5, 10, 20, 50, 100.

Percentiles (p50/p95/p99) are estimated from these buckets, so they're only as precise as the buckets around them.

## Naming and tag guidelines

Every distinct combination of tag values becomes its own time series. To keep the number of series small:

- **Use fixed names:** `workflow`, `step`, `agent` and `status` should come from a small set of constants, such as `"invoice-export"` or `"call-llm"`.
- **Never put per-request values in a tag:** no user IDs, job IDs, document names, prompts or error messages. Those belong in logs and traces.
- **Use kebab-case** for workflow, step and agent names: `invoice-export`, not `InvoiceExport`.
- **Use the same names everywhere:** the same `workflow` value in `StartStep`, `RecordTokenUsage` and `RecordWorkflowRun`, so they can be combined in Seq.
- **Pass the model name as configured,** e.g. `gpt-4o`, not a deployment ID. That way the price lookup works and models can be compared.

## Testing

In unit tests, create `DataflowMetrics` with your own `IMeterFactory` and read the values with a `MeterListener`. `Dataflow.Core.Tests/Diagnostics/MetricsTests.cs` shows how:

```csharp
var pricing = new LlmPricingOptions();
pricing.Models["gpt-4o"] = new ModelPrice { InputPerMillionTokens = 2.5, OutputPerMillionTokens = 10 };

var metrics = new DataflowMetrics(meterFactory, Options.Create(pricing));
```

If the code you're testing doesn't care about metrics, give it a `DataflowMetrics` with a meter factory that nothing listens to. Recording then costs next to nothing.
