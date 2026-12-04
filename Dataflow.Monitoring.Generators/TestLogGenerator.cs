using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dataflow.Monitoring.Generators;

/// <summary>
/// Background service that writes sample logs at every level on an interval,
/// to check that the logging pipeline (e.g. the OpenTelemetry exporter) works.
/// Runs only when the API is started with <c>--generate-telemetry</c>.
/// </summary>
internal sealed partial class TestLogGenerator(ILogger<TestLogGenerator> logger, TimeSpan interval) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogStarted(logger, interval);

        using var timer = new PeriodicTimer(interval);
        var iteration = 0;

        do
        {
            iteration++;

            using (IterationScope(logger, iteration))
            {
                var requestId = Guid.NewGuid();
                var elapsedMs = 50 + (iteration * 137 % 1950);

                LogTrace(logger, iteration);
                LogDebug(logger, iteration);
                LogInformation(logger, iteration, requestId);
                LogWarning(logger, iteration, elapsedMs);

                try
                {
                    throw new InvalidOperationException($"Test exception from iteration {iteration}");
                }
                catch (InvalidOperationException ex)
                {
                    LogError(logger, ex, iteration);
                }

                if (iteration % 10 == 0)
                {
                    LogCritical(logger, iteration);
                }
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    private static readonly Func<ILogger, int, IDisposable?> IterationScope =
        LoggerMessage.DefineScope<int>("TestLogGenerator iteration {Iteration}");

    [LoggerMessage(Level = LogLevel.Information, Message = "Test log generator started, writing logs every {Interval}")]
    private static partial void LogStarted(ILogger logger, TimeSpan interval);

    [LoggerMessage(Level = LogLevel.Trace, Message = "Test trace log {Iteration}")]
    private static partial void LogTrace(ILogger logger, int iteration);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Test debug log {Iteration}")]
    private static partial void LogDebug(ILogger logger, int iteration);

    [LoggerMessage(Level = LogLevel.Information, Message = "Test information log {Iteration} for request {RequestId}")]
    private static partial void LogInformation(ILogger logger, int iteration, Guid requestId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Test warning log {Iteration}: operation took {ElapsedMs} ms")]
    private static partial void LogWarning(ILogger logger, int iteration, int elapsedMs);

    [LoggerMessage(Level = LogLevel.Error, Message = "Test error log {Iteration}")]
    private static partial void LogError(ILogger logger, Exception exception, int iteration);

    [LoggerMessage(Level = LogLevel.Critical, Message = "Test critical log {Iteration}")]
    private static partial void LogCritical(ILogger logger, int iteration);
}
