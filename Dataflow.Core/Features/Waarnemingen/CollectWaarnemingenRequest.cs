using System;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.Core.Features.Waarnemingen;

public sealed record CollectWaarnemingenRequest()
{
    /* Bounding box */
    public required Coordinaten MinCoord { get; set; }
    public required Coordinaten MaxCoord { get; set; }

    public required Guid JobId { get; set; }
}
