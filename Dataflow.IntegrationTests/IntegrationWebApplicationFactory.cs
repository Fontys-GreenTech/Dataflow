using System.Collections.Generic;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Dataflow.IntegrationTests;

internal sealed class IntegrationWebApplicationFactory<TProgram>
    : WebApplicationFactory<TProgram> where TProgram : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            var testConfig = new Dictionary<string, string?>
            {
                ["ConnectionStrings:Redis"] = GlobalSetup.RedisConnectionString,
                ["ResultStore:CacheDirectory"] = GlobalSetup.CacheDirectory
            };

            config.AddInMemoryCollection(testConfig);
        });
    }
}
