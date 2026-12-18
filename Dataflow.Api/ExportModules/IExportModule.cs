using System;
using System.Collections.Generic;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.Api.ExportModules;

public interface IExportModule
{
    public string DisplayName { get; }
    public string InternalName { get; }
    public string ContentType { get; }
    public byte[] Export(IReadOnlyList<Waarneming> waarnemingen);
}
