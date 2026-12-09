using System;
using System.Linq;

namespace Dataflow.Monitoring.Generators;

public static class MonitoringGenerators
{
    /// <summary>
    /// The command line argument that turns the test log and trace generators on.
    /// </summary>
    public const string TelemetryArgument = "--generate-telemetry";

    /// <summary>
    /// The command line argument that turns the CPU and memory load generator on.
    /// </summary>
    public const string LoadArgument = "--generate-load";

    private static readonly string[] Arguments = [TelemetryArgument, LoadArgument];

    /// <summary>
    /// Whether <paramref name="args"/> contains <paramref name="argument"/>.
    /// </summary>
    public static bool IsRequested(string[] args, string argument) =>
        args.Contains(argument, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Returns <paramref name="args"/> without the generator arguments, so the configuration system
    /// doesn't read them as keys without a value.
    /// </summary>
    public static string[] RemoveArguments(string[] args) =>
        [.. args.Where(arg => !Arguments.Contains(arg, StringComparer.OrdinalIgnoreCase))];
}
