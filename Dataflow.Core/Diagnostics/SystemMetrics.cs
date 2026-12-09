using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace Dataflow.Core.Diagnostics;

/// <summary>
/// Whole-machine metrics (CPU, memory, network, disk), named after the OpenTelemetry
/// <c>system.*</c> semantic conventions. Values are read when the exporter collects them.
/// <para>
/// Network and filesystem usage work on every OS. System CPU, memory used and disk I/O
/// are read from <c>/proc</c> and are only reported on Linux (memory falls back to GC info elsewhere).
/// Inside a container, <c>/proc/stat</c> and <c>/proc/meminfo</c> show the host, while network
/// interfaces and filesystems show the container's own view.
/// </para>
/// </summary>
[SuppressMessage("Performance", "CA1812", Justification = "Created by dependency injection as a hosted service")]
internal sealed class SystemMetrics : IHostedService
{
    public const string MeterName = "Dataflow.System";

    private const int DiskSectorSizeInBytes = 512;

    private readonly Lock cpuLock = new();
    private CpuSample? previousCpuSample;

    public SystemMetrics(IMeterFactory meterFactory)
    {
        ArgumentNullException.ThrowIfNull(meterFactory);

        // The meter is owned and disposed by the meter factory.
#pragma warning disable CA2000
        var meter = meterFactory.Create(MeterName);
#pragma warning restore CA2000

        meter.CreateObservableGauge("system.cpu.utilization", ObserveCpuUtilization, unit: "1",
            description: "Fraction of CPU time in use across all cores (0-1), measured since the previous collection");
        meter.CreateObservableUpDownCounter("system.cpu.logical.count", () => (long)Environment.ProcessorCount, unit: "{cpu}",
            description: "Number of logical CPUs");

        meter.CreateObservableUpDownCounter("system.memory.usage", ObserveMemoryUsage, unit: "By",
            description: "System memory in use and free");
        meter.CreateObservableUpDownCounter("system.memory.limit", ObserveMemoryLimit, unit: "By",
            description: "Total system memory");
        meter.CreateObservableGauge("system.memory.utilization", ObserveMemoryUtilization, unit: "1",
            description: "Fraction of system memory in use (0-1)");

        meter.CreateObservableCounter("system.network.io", ObserveNetworkIo, unit: "By",
            description: "Bytes sent and received per network interface");
        meter.CreateObservableCounter("system.network.packet.dropped", ObserveNetworkDropped, unit: "{packet}",
            description: "Incoming packets discarded per network interface");

        meter.CreateObservableUpDownCounter("system.filesystem.usage", ObserveFilesystemUsage, unit: "By",
            description: "Used and free space per mounted filesystem");
        meter.CreateObservableGauge("system.filesystem.utilization", ObserveFilesystemUtilization, unit: "1",
            description: "Fraction of space in use per mounted filesystem (0-1)");

        meter.CreateObservableCounter("system.disk.io", ObserveDiskIo, unit: "By",
            description: "Bytes read from and written to each physical disk (Linux only)");
    }

    // Only registered as a hosted service so the instruments are created at startup.
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // ----- CPU -----

    private IEnumerable<Measurement<double>> ObserveCpuUtilization()
    {
        var current = ReadCpuSample();
        if (current is null)
        {
            return [];
        }

        lock (cpuLock)
        {
            var previous = previousCpuSample;
            previousCpuSample = current;

            if (previous is null)
            {
                return [];
            }

            var totalDelta = current.Total - previous.Total;
            var idleDelta = current.Idle - previous.Idle;

            return totalDelta <= 0
                ? []
                : [new Measurement<double>(1d - ((double)idleDelta / totalDelta))];
        }
    }

    private static CpuSample? ReadCpuSample()
    {
        // First line of /proc/stat: "cpu  user nice system idle iowait irq softirq steal ..."
        var line = ReadFirstLine("/proc/stat");
        if (line is null || !line.StartsWith("cpu ", StringComparison.Ordinal))
        {
            return null;
        }

        var values = line.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Skip(1)
            .Take(8)
            .Select(v => long.Parse(v, CultureInfo.InvariantCulture))
            .ToArray();

        if (values.Length < 5)
        {
            return null;
        }

        var idle = values[3] + values[4]; // idle + iowait
        return new CpuSample(values.Sum(), idle);
    }

    private sealed record CpuSample(long Total, long Idle);

    // ----- Memory -----

    private static IEnumerable<Measurement<long>> ObserveMemoryUsage()
    {
        if (ReadMemory() is not { } memory)
        {
            return [];
        }

        return
        [
            new Measurement<long>(memory.Used, new KeyValuePair<string, object?>("system.memory.state", "used")),
            new Measurement<long>(memory.Total - memory.Used, new KeyValuePair<string, object?>("system.memory.state", "free")),
        ];
    }

    private static IEnumerable<Measurement<long>> ObserveMemoryLimit() =>
        ReadMemory() is { } memory ? [new Measurement<long>(memory.Total)] : [];

    private static IEnumerable<Measurement<double>> ObserveMemoryUtilization() =>
        ReadMemory() is { Total: > 0 } memory ? [new Measurement<double>((double)memory.Used / memory.Total)] : [];

    private static MemorySample? ReadMemory()
    {
        if (File.Exists("/proc/meminfo"))
        {
            long? total = null;
            long? available = null;

            foreach (var line in File.ReadLines("/proc/meminfo"))
            {
                if (line.StartsWith("MemTotal:", StringComparison.Ordinal))
                {
                    total = ParseMemInfoKilobytes(line);
                }
                else if (line.StartsWith("MemAvailable:", StringComparison.Ordinal))
                {
                    available = ParseMemInfoKilobytes(line);
                }

                if (total is not null && available is not null)
                {
                    return new MemorySample(total.Value, total.Value - available.Value);
                }
            }
        }

        // Other platforms: the GC knows total and in-use physical memory as of the last collection.
        var gcInfo = GC.GetGCMemoryInfo();
        return gcInfo.TotalAvailableMemoryBytes > 0
            ? new MemorySample(gcInfo.TotalAvailableMemoryBytes, gcInfo.MemoryLoadBytes)
            : null;
    }

    private static long ParseMemInfoKilobytes(string line)
    {
        // "MemTotal:       32617844 kB"
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return long.Parse(parts[1], CultureInfo.InvariantCulture) * 1024;
    }

    private sealed record MemorySample(long Total, long Used);

    // ----- Network -----

    private static IEnumerable<Measurement<long>> ObserveNetworkIo()
    {
        foreach (var networkInterface in GetActiveNetworkInterfaces())
        {
            var statistics = networkInterface.GetIPStatistics();
            var device = new KeyValuePair<string, object?>("network.interface.name", networkInterface.Name);

            yield return new Measurement<long>(statistics.BytesReceived, device, new KeyValuePair<string, object?>("network.io.direction", "receive"));
            yield return new Measurement<long>(statistics.BytesSent, device, new KeyValuePair<string, object?>("network.io.direction", "transmit"));
        }
    }

    private static IEnumerable<Measurement<long>> ObserveNetworkDropped()
    {
        foreach (var networkInterface in GetActiveNetworkInterfaces())
        {
            var statistics = networkInterface.GetIPStatistics();
            yield return new Measurement<long>(
                statistics.IncomingPacketsDiscarded,
                new KeyValuePair<string, object?>("network.interface.name", networkInterface.Name),
                new KeyValuePair<string, object?>("network.io.direction", "receive"));
        }
    }

    private static IEnumerable<NetworkInterface> GetActiveNetworkInterfaces() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                        && n.NetworkInterfaceType != NetworkInterfaceType.Loopback);

    // ----- Filesystem -----

    private static IEnumerable<Measurement<long>> ObserveFilesystemUsage()
    {
        foreach (var drive in GetFixedDrives())
        {
            var mountpoint = new KeyValuePair<string, object?>("system.filesystem.mountpoint", drive.Mountpoint);
            yield return new Measurement<long>(drive.Used, mountpoint, new KeyValuePair<string, object?>("system.filesystem.state", "used"));
            yield return new Measurement<long>(drive.Free, mountpoint, new KeyValuePair<string, object?>("system.filesystem.state", "free"));
        }
    }

    private static IEnumerable<Measurement<double>> ObserveFilesystemUtilization() =>
        GetFixedDrives()
            .Where(d => d.Total > 0)
            .Select(d => new Measurement<double>(
                (double)d.Used / d.Total,
                new KeyValuePair<string, object?>("system.filesystem.mountpoint", d.Mountpoint)));

    private static List<DriveSample> GetFixedDrives()
    {
        var drives = new List<DriveSample>();

        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady || drive.TotalSize == 0)
                {
                    continue;
                }

                drives.Add(new DriveSample(drive.Name, drive.TotalSize, drive.TotalSize - drive.AvailableFreeSpace, drive.AvailableFreeSpace));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Some mounts (e.g. other users' FUSE mounts) can't be read; skip them.
            }
        }

        return drives;
    }

    private sealed record DriveSample(string Mountpoint, long Total, long Used, long Free);

    // ----- Disk I/O -----

    private static IEnumerable<Measurement<long>> ObserveDiskIo()
    {
        if (!File.Exists("/proc/diskstats"))
        {
            yield break;
        }

        // Fields: major minor name reads merged sectors_read ms_reading writes merged sectors_written ...
        foreach (var line in File.ReadLines("/proc/diskstats"))
        {
            var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 10 || !IsPhysicalDisk(fields[2]))
            {
                continue;
            }

            var device = new KeyValuePair<string, object?>("system.device", fields[2]);
            var bytesRead = long.Parse(fields[5], CultureInfo.InvariantCulture) * DiskSectorSizeInBytes;
            var bytesWritten = long.Parse(fields[9], CultureInfo.InvariantCulture) * DiskSectorSizeInBytes;

            yield return new Measurement<long>(bytesRead, device, new KeyValuePair<string, object?>("disk.io.direction", "read"));
            yield return new Measurement<long>(bytesWritten, device, new KeyValuePair<string, object?>("disk.io.direction", "write"));
        }
    }

    private static bool IsPhysicalDisk(string name) =>
        // Whole disks have an entry in /sys/block, partitions don't (so they're not counted twice).
        // Loop, RAM and device-mapper devices sit on top of physical disks, so skip those too.
        Directory.Exists(Path.Combine("/sys/block", name))
        && !name.StartsWith("loop", StringComparison.Ordinal)
        && !name.StartsWith("ram", StringComparison.Ordinal)
        && !name.StartsWith("zram", StringComparison.Ordinal)
        && !name.StartsWith("dm-", StringComparison.Ordinal);

    private static string? ReadFirstLine(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using var reader = new StreamReader(path);
        return reader.ReadLine();
    }
}
