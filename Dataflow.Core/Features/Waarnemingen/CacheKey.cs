using Dataflow.Core.Features.Waarnemingen;
using Dataflow.ResultStore.Waarnemingen;

namespace Dataflow.Cache.Models;

public static class CacheKey
{
    public static string ToKey(CollectWaarnemingenRequest request)
    {
        return $"MinCoord: {request.MinCoord},  MaxCoord: {request.MaxCoord}, DateFrom: {request.DateFrom}, DateTo: {request.DateTo}";
    }
}
