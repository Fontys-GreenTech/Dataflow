using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dataflow.Monitoring.Generators;

/// <summary>
/// Background service that creates a sample trace (a root span with nested child spans) on an interval,
/// to check that trace export (e.g. to Seq) works. Logs written inside the spans carry the trace id,
/// so they show up linked to the trace. It also records the workflow and token metrics from <see cref="DataflowMetrics"/>.
/// Runs only when the API is started with <c>--generate-telemetry</c>.
/// </summary>
internal sealed partial class TestTraceGenerator(ILogger<TestTraceGenerator> logger, DataflowMetrics metrics, TimeSpan interval) : BackgroundService
{
    private const string WorkflowName = "test-workflow";

    // The name must match a source the tracer listens to (the API registers "Dataflow*").
    public const string ActivitySourceName = "Dataflow.Monitoring.Generators.TestTraceGenerator";

    private static readonly ActivitySource Source = new(ActivitySourceName);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogStarted(logger, interval);

        using var timer = new PeriodicTimer(interval);
        var iteration = 0;

        do
        {
            iteration++;
            await GenerateTraceAsync(iteration, stoppingToken).ConfigureAwait(false);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    private async Task GenerateTraceAsync(int iteration, CancellationToken cancellationToken)
    {
        var startTimestamp = Stopwatch.GetTimestamp();

        using var root = Source.StartActivity("TestTraceGenerator.ProcessJob", ActivityKind.Server);
        root?.SetTag("test.iteration", iteration);
        root?.SetTag("job.id", Guid.NewGuid().ToString());

        LogTraceStarted(logger, iteration);

        using (var load = Source.StartActivity("LoadInput"))
        using (metrics.StartStep(WorkflowName, "LoadInput"))
        {
            load?.SetTag("input.rows", 100 + (iteration * 37 % 900));
            await Task.Delay(TimeSpan.FromMilliseconds(20 + (iteration * 13 % 80)), cancellationToken).ConfigureAwait(false);
        }

        using (var call = Source.StartActivity("CallLlm", ActivityKind.Client))
        using (metrics.StartStep(WorkflowName, "CallLlm"))
        {
            // Every 3rd trace needs a retry, so the retry metric has data.
            if (iteration % 3 == 0)
            {
                metrics.RecordStepRetry(WorkflowName, "CallLlm");
            }

            // Alternate between a priced and an unpriced model, so both cost paths are covered.
            var model = iteration % 2 == 0 ? "gpt-4o" : "test-unpriced-model";
            var inputTokens = 500 + (iteration * 71 % 1500);
            var outputTokens = 100 + (iteration * 43 % 600);

            call?.SetTag("gen_ai.request.model", model);
            call?.SetTag("gen_ai.usage.input_tokens", inputTokens);
            call?.SetTag("gen_ai.usage.output_tokens", outputTokens);
            await Task.Delay(TimeSpan.FromMilliseconds(50 + (iteration * 29 % 200)), cancellationToken).ConfigureAwait(false);

            metrics.RecordTokenUsage(model, agent: "test-agent", workflow: WorkflowName, inputTokens, outputTokens);
        }

        using (var save = Source.StartActivity("SaveResult"))
        using (var step = metrics.StartStep(WorkflowName, "SaveResult"))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10 + (iteration * 7 % 40)), cancellationToken).ConfigureAwait(false);

            // Every 5th trace fails, so error spans and failed steps can be checked too.
            if (iteration % 5 == 0)
            {
                var exception = new InvalidOperationException($"Test failure in trace {iteration}");
                save?.AddException(exception);
                save?.SetStatus(ActivityStatusCode.Error, exception.Message);
                root?.SetStatus(ActivityStatusCode.Error, "SaveResult failed");
                step.Fail();
                LogTraceFailed(logger, exception, iteration);
                metrics.RecordWorkflowRun(WorkflowName, "failed", Stopwatch.GetElapsedTime(startTimestamp), iterations: 3);
                return;
            }
        }

        // Every 7th run pretends to hit the iteration limit (an endless agent loop).
        if (iteration % 7 == 0)
        {
            metrics.RecordIterationLimitExceeded(WorkflowName);
            metrics.RecordWorkflowRun(WorkflowName, "iteration_limit", Stopwatch.GetElapsedTime(startTimestamp), iterations: 50);
            return;
        }

        root?.SetStatus(ActivityStatusCode.Ok);
        LogTraceCompleted(logger, iteration);
        metrics.RecordWorkflowRun(WorkflowName, "success", Stopwatch.GetElapsedTime(startTimestamp), iterations: 1 + (iteration % 4));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Test trace generator started, creating a trace every {Interval}")]
    private static partial void LogStarted(ILogger logger, TimeSpan interval);

    [LoggerMessage(Level = LogLevel.Information, Message = "Test trace {Iteration} started")]
    private static partial void LogTraceStarted(ILogger logger, int iteration);

    [LoggerMessage(Level = LogLevel.Information, Message = "Test trace {Iteration} completed")]
    private static partial void LogTraceCompleted(ILogger logger, int iteration);

    [LoggerMessage(Level = LogLevel.Error, Message = "Test trace {Iteration} failed")]
    private static partial void LogTraceFailed(ILogger logger, Exception exception, int iteration);
}
