using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dataflow.Core.Diagnostics;

/// <summary>
/// Background service that creates a sample trace (a root span with nested child spans) on an interval,
/// to check that trace export (e.g. to Seq) works. Logs written inside the spans carry the trace id,
/// so they show up linked to the trace.
/// Enable with <c>Logging:TestTraceGenerator:Enabled</c>.
/// </summary>
internal sealed partial class TestTraceGenerator(ILogger<TestTraceGenerator> logger, TimeSpan interval) : BackgroundService
{
    // The name must match a source the tracer listens to (the API registers "Dataflow*").
    public const string ActivitySourceName = "Dataflow.Core.TestTraceGenerator";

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
        using var root = Source.StartActivity("TestTraceGenerator.ProcessJob", ActivityKind.Server);
        root?.SetTag("test.iteration", iteration);
        root?.SetTag("job.id", Guid.NewGuid().ToString());

        LogTraceStarted(logger, iteration);

        using (var load = Source.StartActivity("LoadInput"))
        {
            load?.SetTag("input.rows", 100 + (iteration * 37 % 900));
            await Task.Delay(TimeSpan.FromMilliseconds(20 + (iteration * 13 % 80)), cancellationToken).ConfigureAwait(false);
        }

        using (var call = Source.StartActivity("CallExternalService", ActivityKind.Client))
        {
            call?.SetTag("server.address", "example.internal");
            call?.SetTag("http.request.method", "GET");
            call?.SetTag("http.response.status_code", 200);
            await Task.Delay(TimeSpan.FromMilliseconds(50 + (iteration * 29 % 200)), cancellationToken).ConfigureAwait(false);
        }

        using (var save = Source.StartActivity("SaveResult"))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10 + (iteration * 7 % 40)), cancellationToken).ConfigureAwait(false);

            // Every 5th trace fails, so error spans can be checked too.
            if (iteration % 5 == 0)
            {
                var exception = new InvalidOperationException($"Test failure in trace {iteration}");
                save?.AddException(exception);
                save?.SetStatus(ActivityStatusCode.Error, exception.Message);
                root?.SetStatus(ActivityStatusCode.Error, "SaveResult failed");
                LogTraceFailed(logger, exception, iteration);
                return;
            }
        }

        root?.SetStatus(ActivityStatusCode.Ok);
        LogTraceCompleted(logger, iteration);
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
