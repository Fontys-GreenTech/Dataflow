using System;

namespace Dataflow.Core.Options;

public static class RedisCacheOptions
{
    public static TimeSpan cacheDuration {get {return new TimeSpan(2, 0, 0);}}

}
