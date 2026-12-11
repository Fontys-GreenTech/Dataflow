using System.Net.Http;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.DependencyInjection;

namespace Dataflow.IntegrationTests;

internal abstract class IntegrationTestBase
{
    protected IntegrationWebApplicationFactory<Program> Factory { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;
    protected WaarnemingCache WaarnemingCache { get; private set; } = null!;

    [SetUp]
    public void SetUp()
    {
        Factory = new IntegrationWebApplicationFactory<Program>();
        Client = Factory.CreateClient();
        WaarnemingCache = Factory.Services.GetRequiredService<WaarnemingCache>();
    }

    [TearDown]
    public void TearDown()
    {
        Client.Dispose();
        Factory.Dispose();
    }
}
