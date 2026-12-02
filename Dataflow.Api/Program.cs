using Dataflow.Api.ApplicationExtensions;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDataflowApi(builder.Configuration);
builder.Services.AddOpenTelemetry(builder.Configuration);

var app = builder.Build();
app.UseDataflowApi();

app.Run();

public abstract partial class Program;
