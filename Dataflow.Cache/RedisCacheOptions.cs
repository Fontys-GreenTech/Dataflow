namespace Dataflow.Cache;

public sealed record RedisCacheOptions
{
    public int CacheDurationInHours { get; set; }
}
