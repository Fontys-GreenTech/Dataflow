using System;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.Core.Features.Waarnemingen;

public sealed record CollectWaarnemingenRequest()
{
    /* Bounding box */
    public required Coordinaten MinCoord { get; set; }
    public required Coordinaten MaxCoord { get; set; }

    /* Date span */
    public required DateOnly DateFrom { get; set; }
    public required DateOnly DateTo { get; set; }

    public required Guid JobId { get; set; }
}
