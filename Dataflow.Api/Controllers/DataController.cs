using System;
using System.Threading;
using System.Threading.Tasks;
using Dataflow.ResultStore;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http;

namespace Dataflow.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class DataController
{
    [HttpGet("~/Modules")]
    public IActionResult GetModules()
    {
        throw new NotImplementedException();
    }

    [HttpGet("{JobId}")]
    public IActionResult GetModule([FromQuery] string Type, int JobId)
    {
        throw new NotImplementedException();
    }

}
