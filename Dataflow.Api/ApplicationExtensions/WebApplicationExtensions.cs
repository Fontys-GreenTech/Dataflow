using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;

namespace Dataflow.Api.ApplicationExtensions;

internal static class WebApplicationExtensions
{
    public static WebApplication UseDataflowApi(this WebApplication app)
    {
        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.UseHttpsRedirection();

        app.UseAuthorization();

        // Gebruikt door de readiness- en liveness-probes in k8s/deployment.yaml.
        app.MapHealthChecks("/healthz");

        app.MapControllers();
        app.UseRouting();

        return app;
    }
}
