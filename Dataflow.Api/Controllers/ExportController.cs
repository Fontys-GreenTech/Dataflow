using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.Api.ExportModules;
using Dataflow.ResultStore;
using Dataflow.ResultStore.Waarnemingen;
using Microsoft.AspNetCore.Mvc;

namespace Dataflow.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class ExportController(IEnumerable<IExportModule> modules, WaarnemingResultStore store) : ControllerBase
{
    [HttpGet("~/Modules")]
    public IActionResult GetModules()
    {
        var result = modules.Select(m => new
        {
            m.DisplayName,
            m.InternalName
        }
        );
        return Ok(result);
    }

    [HttpGet("{jobId}")]
    public async Task<IActionResult> GetModule([FromQuery] string type, Guid jobId, CancellationToken ct)
    {
        IExportModule? module = modules.FirstOrDefault(m => m.InternalName == type);
        if (module is null)
        {
            return NotFound($"Export module '{type}' not found.");
        }

        var result = await store.GetAsync(jobId, ct);
        if (result is null)
        {
            return NotFound($"Job: '{jobId}' not found.");
        }
        
        byte[] resultaat = module.Export(result.Waarnemingen);

        return File(resultaat, module.ContentType);
    }
}
