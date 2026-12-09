using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Linq;
using Dataflow.Core.Diagnostics;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Dataflow.Core.Tests.Diagnostics;

// A fresh instance per test, so each test has its own listener and recorded measurements.
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class MetricsTests : IDisposable
{
    private readonly TestMeterFactory meterFactory = new();
    private readonly MeterListener listener = new();
    private readonly List<RecordedMeasurement> measurements = [];

    public MetricsTests()
    {
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name is DataflowMetrics.MeterName or SystemMetrics.MeterName)
            {
                l.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>(Record);
        listener.SetMeasurementEventCallback<double>(Record);
        listener.Start();
    }

    [Test]
    public void RecordTokenUsage_PricedModel_RecordsTokensAndCost()
    {
        var metrics = CreateDataflowMetrics();

        metrics.RecordTokenUsage("gpt-4o", "agent", "workflow", inputTokens: 1_000_000, outputTokens: 500_000);

        var tokens = measurements.Where(m => m.Name == "dataflow.llm.token.usage").ToList();
        tokens.Single(m => (string?)m.Tags["gen_ai.token.type"] == "input").Value.ShouldBe(1_000_000);
        tokens.Single(m => (string?)m.Tags["gen_ai.token.type"] == "output").Value.ShouldBe(500_000);

        var cost = measurements.Single(m => m.Name == "dataflow.llm.cost");
        cost.Value.ShouldBe(2.5 + 5.0);
        cost.Tags["currency"].ShouldBe("USD");
        cost.Tags.ShouldNotContainKey("gen_ai.token.type");
        measurements.ShouldNotContain(m => m.Name == "dataflow.llm.token.unpriced");
    }

    [Test]
    public void RecordTokenUsage_UnpricedModel_RecordsUnpricedTokensInsteadOfCost()
    {
        var metrics = CreateDataflowMetrics();

        metrics.RecordTokenUsage("unknown-model", "agent", "workflow", inputTokens: 100, outputTokens: 50);

        measurements.ShouldNotContain(m => m.Name == "dataflow.llm.cost");
        measurements.Single(m => m.Name == "dataflow.llm.token.unpriced").Value.ShouldBe(150);
    }

    [Test]
    public void StartStep_TracksActiveAndRecordsDurationWithStatus()
    {
        var metrics = CreateDataflowMetrics();

        using (var step = metrics.StartStep("workflow", "step"))
        {
            measurements.Where(m => m.Name == "dataflow.workflow.step.active").Sum(m => m.Value).ShouldBe(1);
            step.Fail();
        }

        measurements.Where(m => m.Name == "dataflow.workflow.step.active").Sum(m => m.Value).ShouldBe(0);
        var duration = measurements.Single(m => m.Name == "dataflow.workflow.step.duration");
        duration.Tags["dataflow.workflow.step.status"].ShouldBe("failed");
        duration.Tags["dataflow.workflow.step"].ShouldBe("step");
    }

    [Test]
    public void SystemMetrics_ReportsMemoryFilesystemAndNetwork()
    {
        using var systemMetrics = new SystemMetricsHandle(meterFactory);

        listener.RecordObservableInstruments();

        measurements.ShouldContain(m => m.Name == "system.memory.limit" && m.Value > 0);
        measurements.ShouldContain(m => m.Name == "system.memory.usage" && (string?)m.Tags["system.memory.state"] == "used");
        measurements.ShouldContain(m => m.Name == "system.filesystem.usage");
        measurements.ShouldContain(m => m.Name == "system.cpu.logical.count" && m.Value == Environment.ProcessorCount);
    }

    [Test]
    public void SystemMetrics_OnLinux_ReportsCpuUtilizationAndDiskIo()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Ignore("System CPU and disk I/O are only read on Linux");
        }

        using var systemMetrics = new SystemMetricsHandle(meterFactory);

        // CPU utilization needs two samples.
        listener.RecordObservableInstruments();
        System.Threading.Thread.Sleep(100);
        listener.RecordObservableInstruments();

        var cpu = measurements.Single(m => m.Name == "system.cpu.utilization");
        cpu.Value.ShouldBeInRange(0, 1);
        measurements.ShouldContain(m => m.Name == "system.disk.io");
    }

    public void Dispose()
    {
        listener.Dispose();
        meterFactory.Dispose();
    }

    private DataflowMetrics CreateDataflowMetrics()
    {
        // Not the default (EUR), so the test shows the configured currency ends up on the cost tag.
        var pricing = new LlmPricingOptions { Currency = "USD" };
        pricing.Models["gpt-4o"] = new ModelPrice { InputPerMillionTokens = 2.5, OutputPerMillionTokens = 10 };
        return new DataflowMetrics(meterFactory, Options.Create(pricing));
    }

    private void Record<T>(Instrument instrument, T value, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state)
        where T : struct
    {
        var tagDictionary = new Dictionary<string, object?>();
        foreach (var tag in tags)
        {
            tagDictionary[tag.Key] = tag.Value;
        }

        measurements.Add(new RecordedMeasurement(instrument.Name, Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture), tagDictionary));
    }

    private sealed record RecordedMeasurement(string Name, double Value, Dictionary<string, object?> Tags);

    // SystemMetrics only creates instruments; this just keeps it in a using block.
    private sealed class SystemMetricsHandle(IMeterFactory meterFactory) : IDisposable
    {
        public SystemMetrics Instance { get; } = new(meterFactory);

        public void Dispose()
        {
        }
    }

    private sealed class TestMeterFactory : IMeterFactory
    {
        private readonly List<Meter> meters = [];

        public Meter Create(MeterOptions options)
        {
            var meter = new Meter(options);
            meters.Add(meter);
            return meter;
        }

        public void Dispose()
        {
            foreach (var meter in meters)
            {
                meter.Dispose();
            }
        }
    }
}
