using System;
using System.Linq;
using Dataflow.Api.ApplicationExtensions;
using Dataflow.Monitoring.Generators;
using Dataflow.Monitoring.Generators.ApplicationExtensions;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDataflowApi(builder.Configuration);
builder.Services.AddOpenTelemetry(builder.Configuration);

// -------------------------------------------------------
// Test generators from Dataflow.Monitoring.Generators:
// --generate-telemetry: sample logs, traces and workflow/LLM metrics.
// --generate-load: steady CPU and memory load.
var generateTelemetry = MonitoringGenerators.IsRequested(args, MonitoringGenerators.TelemetryArgument);
var generateLoad = MonitoringGenerators.IsRequested(args, MonitoringGenerators.LoadArgument);
_ = MonitoringGenerators.RemoveArguments(args);
if (generateTelemetry)
{
    builder.Services.AddMonitoringGenerators();
}

if (generateLoad)
{
    builder.Services.AddLoadGenerator(builder.Configuration);
}
// -------------------------------------------------------

var app = builder.Build();
app.UseDataflowApi();

app.Run();

public abstract partial class Program;
