using System;
using System.Collections.Generic;
using System.Linq;
using Dataflow.ResultStore;
using Microsoft.AspNetCore.Mvc;
using Dataflow.Api.ExportModules;

namespace Dataflow.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class DataController:ControllerBase
{
    private readonly IEnumerable<IExportModule> _modules;

    public DataController(IEnumerable<IExportModule> modules) => _modules = modules;

    [HttpGet("~/Modules")]
    public IActionResult GetModules()
    {
        var result = _modules.Select(m => new
            {
                m.DisplayName,
                m.InternalName
            }
        );
        return Ok(result);
    }

    [HttpGet("{JobId}")]
    public IActionResult GetModule([FromQuery] string type, int jobId)
    {
        IExportModule? module = _modules.FirstOrDefault(m => m.InternalName == type);

        if (module == null)
        {
            return NotFound($"Export module '{type}' not found.");
        }

        List<Waarneming> waarnemingen = new List<Waarneming>();//GetWaarnemingen(jobId);
        
        byte[] resultaat = module.Export(waarnemingen);

        return File(resultaat, module.ContentType);
    }
}
