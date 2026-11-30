using System;
using System.Collections.Generic;
using Dataflow.ResultStore;

namespace Dataflow.Api.ExportModules;

public interface IExportModule
{
    public byte[] Export(List<Waarneming> waarnemingen);
}
