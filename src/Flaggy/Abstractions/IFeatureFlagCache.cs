using Flaggy.Models;

namespace Flaggy.Abstractions;

/// <summary>
/// Interface for feature flag caching strategies
/// </summary>
public interface IFeatureFlagCache
{
    /// <summary>
    /// Gets a feature flag from cache
    /// </summary>
    Task<FeatureFlag?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets a feature flag in cache
    /// </summary>
    Task SetAsync(string key, FeatureFlag flag, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a specific flag from cache
    /// </summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears all flags from cache
    /// </summary>
    Task ClearAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets all feature flags in cache
    /// </summary>
    Task SetAllAsync(IEnumerable<FeatureFlag> flags, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all feature flags from cache
    /// </summary>
    Task<IEnumerable<FeatureFlag>> GetAllAsync(CancellationToken cancellationToken = default);
}
