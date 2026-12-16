namespace Dataflow.Core.Features.Waarnemingen;

public static class CacheKey
{
    public static string ToKey(CollectWaarnemingenRequest request)
    {
        return $"MinCoord: {request.MinCoord},  MaxCoord: {request.MaxCoord}, DateFrom: {request.DateFrom}, DateTo: {request.DateTo}";
    }
}
