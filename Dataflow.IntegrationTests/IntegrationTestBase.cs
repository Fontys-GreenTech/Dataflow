using System.Net.Http;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.Extensions.DependencyInjection;

namespace Dataflow.IntegrationTests;

internal abstract class IntegrationTestBase
{
    protected IntegrationWebApplicationFactory<Program> Factory { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;
    protected WaarnemingResultStore WaarnemingResultStore { get; private set; } = null!;

    [SetUp]
    public void SetUp()
    {
        Factory = new IntegrationWebApplicationFactory<Program>();
        Client = Factory.CreateClient();
        WaarnemingResultStore = Factory.Services.GetRequiredService<WaarnemingResultStore>();
    }

    [TearDown]
    public void TearDown()
    {
        Client.Dispose();
        Factory.Dispose();
    }
}
