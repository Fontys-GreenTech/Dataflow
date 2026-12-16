namespace Dataflow.ResultStore;

public sealed record ResultStoreOptions
{
    public const string SectionName = "ResultStore";

    /// <summary>How often expired results are deleted from disk.</summary>
    public int CleanupIntervalInHours { get; set; }

    /// <summary>A result expires after not being read for this long.</summary>
    public int ExpirationTimeInHours { get; set; }

    /// <summary>Where the cache file lives. Defaults to a folder in the temp directory.</summary>
    public string? CacheDirectory { get; set; }
}
