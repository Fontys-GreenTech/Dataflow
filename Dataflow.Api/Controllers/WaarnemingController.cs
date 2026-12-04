using System;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Core.Agents;
using Dataflow.ResultStore;
using Microsoft.AspNetCore.Mvc;

namespace Dataflow.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class WaarnemingController(WaarnemingCache cache, FormattingAgent formatting, ValidationAgent validation) : ControllerBase
{
    [HttpGet("{id:guid}", Name = "GetWaarneming")]
    public async Task<Waarneming> Get([FromRoute] Guid id, CancellationToken ct)
    {
        return (await cache.GetAsync(id, ct))!;
    }

    [HttpPost("formatting")]
    public async Task<string> GetFormatting([FromBody] string prompt)
    {
        var result = await formatting.SendAsync(prompt);
        return result;
    }

    [HttpGet("validation")]
    public async Task<string> GetValidation()
    {
        var result = await validation.SendAsync("Hoeveel vogels zijn er?");
        return result;
    }
}
