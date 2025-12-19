namespace Flaggy.Enums;

/// <summary>
/// Specifies the caching provider to use for feature flags
/// </summary>
public enum CachingProvider
{
    /// <summary>
    /// Use in-memory caching (IMemoryCache)
    /// </summary>
    Memory = 0,

    /// <summary>
    /// Use Redis caching (requires Flaggy.Caching.Redis package)
    /// </summary>
    Redis = 1
}
