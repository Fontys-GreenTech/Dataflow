using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dataflow.Monitoring.Generators;

/// <summary>
/// Settings for <see cref="LoadGenerator"/>, from <c>Logging:LoadGenerator</c>.
/// </summary>
public sealed class LoadGeneratorOptions
{
    public const string SectionName = "Logging:LoadGenerator";

    /// <summary>Number of threads that burn CPU. Default 1, capped at the number of logical cores.</summary>
    public int CpuThreads { get; set; } = 1;

    /// <summary>How busy each CPU thread is, 0-100. Default 50.</summary>
    public int CpuUtilizationPercent { get; set; } = 50;

    /// <summary>Memory to allocate and hold, in megabytes. Default 256.</summary>
    public int MemoryMegabytes { get; set; } = 256;
}

/// <summary>
/// Background service that puts a steady CPU and memory load on the machine, to check that
/// <c>SystemMetrics</c> and the process/runtime metrics show up (and react) in Seq.
/// Runs only when the API is started with <c>--generate-load</c>.
/// </summary>
internal sealed partial class LoadGenerator(ILogger<LoadGenerator> logger, LoadGeneratorOptions options) : BackgroundService
{
    // Length of one busy/idle cycle. Short enough that utilization looks smooth on a 10 s metric export.
    private static readonly TimeSpan CycleLength = TimeSpan.FromMilliseconds(100);

    private const int MegabyteInBytes = 1024 * 1024;

    // Writing one byte per page is enough to make the OS commit the page, so the memory shows up as used.
    private const int PageSize = 4096;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cpuThreads = Math.Clamp(options.CpuThreads, 0, Environment.ProcessorCount);
        var utilization = Math.Clamp(options.CpuUtilizationPercent, 0, 100);
        var memoryMegabytes = Math.Max(options.MemoryMegabytes, 0);

        LogStarted(logger, cpuThreads, utilization, memoryMegabytes);

        var memory = AllocateMemory(memoryMegabytes);

        var cpuTasks = Enumerable.Range(0, utilization > 0 ? cpuThreads : 0)
            .Select(_ => Task.Factory.StartNew(
                () => BurnCpu(utilization, stoppingToken),
                stoppingToken,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default))
            .ToArray();

        try
        {
            await Task.WhenAll(cpuTasks).ConfigureAwait(false);
            await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down.
        }
        finally
        {
            // Keep the memory alive until the service stops.
            GC.KeepAlive(memory);
            LogStopped(logger);
        }
    }

    private static List<byte[]> AllocateMemory(int megabytes)
    {
        var chunks = new List<byte[]>(megabytes);
        for (var i = 0; i < megabytes; i++)
        {
            var chunk = new byte[MegabyteInBytes];
            for (var offset = 0; offset < chunk.Length; offset += PageSize)
            {
                chunk[offset] = 1;
            }

            chunks.Add(chunk);
        }

        return chunks;
    }

    private static void BurnCpu(int utilizationPercent, CancellationToken cancellationToken)
    {
        var busyTicks = (long)(CycleLength.TotalSeconds * Stopwatch.Frequency * utilizationPercent / 100);
        var idleTime = CycleLength * ((100 - utilizationPercent) / 100.0);

        while (!cancellationToken.IsCancellationRequested)
        {
            var start = Stopwatch.GetTimestamp();
            while (Stopwatch.GetTimestamp() - start < busyTicks)
            {
                Thread.SpinWait(1_000);
            }

            if (idleTime > TimeSpan.Zero)
            {
                cancellationToken.WaitHandle.WaitOne(idleTime);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Load generator started: {CpuThreads} CPU thread(s) at {UtilizationPercent}% and {MemoryMegabytes} MB of memory")]
    private static partial void LogStarted(ILogger logger, int cpuThreads, int utilizationPercent, int memoryMegabytes);

    [LoggerMessage(Level = LogLevel.Information, Message = "Load generator stopped")]
    private static partial void LogStopped(ILogger logger);
}
