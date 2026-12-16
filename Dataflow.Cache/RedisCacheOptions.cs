using System;

namespace Dataflow.Core.Options;

public sealed record RedisCacheOptions
{
    public int CacheDurationInHours { get; set; }
}
