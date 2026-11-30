using System;
using System.Collections.Generic;
using Dataflow.ResultStore;

namespace Dataflow.Api.ExportModules.Modules;

public class JsonModule:IExportModule
{
    public string DisplayName => "Json Module";
    public string InternalName => "json_module";
    public string ContentType => "application/json";

    public byte[] Export(List<Waarneming> waarnemingen)
    {
        throw new NotImplementedException();
    }
}
