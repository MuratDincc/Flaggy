using Flaggy.Abstractions;
using Flaggy.Models;
using Microsoft.Extensions.Logging;

namespace Flaggy.Services;

public class FeatureFlagService : IFeatureFlagService
{
    private readonly IFeatureFlagProvider _provider;
    private readonly IFeatureFlagCache _cache;
    private readonly ILogger<FeatureFlagService> _logger;
    private readonly TimeSpan _cacheExpiration;
    private DateTime _lastRefresh = DateTime.MinValue;

    public FeatureFlagService(
        IFeatureFlagProvider provider,
        IFeatureFlagCache cache,
        ILogger<FeatureFlagService> logger,
        TimeSpan? cacheExpiration = null)
    {
        _provider = provider;
        _cache = cache;
        _logger = logger;
        _cacheExpiration = cacheExpiration ?? TimeSpan.FromMinutes(5);
    }

    public async Task<bool> IsEnabledAsync(string key, CancellationToken cancellationToken = default)
    {
        var flag = await GetFlagAsync(key, cancellationToken);
        return flag?.IsEnabled ?? false;
    }

    public async Task<string?> GetValueAsync(string key, string? defaultValue = null, CancellationToken cancellationToken = default)
    {
        var flag = await GetFlagAsync(key, cancellationToken);
        var value = flag?.IsEnabled == true ? flag.Value : null;
        return value ?? defaultValue;
    }

    public async Task<T?> GetValueAsync<T>(string key, T? defaultValue = null, CancellationToken cancellationToken = default) where T : struct
    {
        var value = await GetValueAsync(key, null, cancellationToken);
        if (string.IsNullOrEmpty(value))
        {
            return defaultValue;
        }

        try
        {
            var converter = System.ComponentModel.TypeDescriptor.GetConverter(typeof(T));
            if (converter.CanConvertFrom(typeof(string)))
            {
                return (T?)converter.ConvertFromString(value);
            }
            return defaultValue;
        }
        catch
        {
            return defaultValue;
        }
    }

    public async Task<FeatureFlag?> GetFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        await EnsureCacheIsValid(cancellationToken);

        var cachedFlag = await _cache.GetAsync(key, cancellationToken);
        if (cachedFlag != null)
        {
            return cachedFlag;
        }

        try
        {
            var flag = await _provider.GetFlagAsync(key, cancellationToken);
            if (flag != null)
            {
                await _cache.SetAsync(key, flag, cancellationToken);
            }
            return flag;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving feature flag: {Key}", key);
            return null;
        }
    }

    public async Task<IEnumerable<FeatureFlag>> GetAllFlagsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureCacheIsValid(cancellationToken);
        var cachedFlags = await _cache.GetAllAsync(cancellationToken);

        if (cachedFlags.Any())
        {
            return cachedFlags;
        }

        // If cache is empty, refresh it
        await RefreshCacheAsync(cancellationToken);
        return await _cache.GetAllAsync(cancellationToken);
    }

    public async Task RefreshCacheAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var flags = await _provider.GetAllFlagsAsync(cancellationToken);
            var flagList = flags.ToList();

            await _cache.ClearAsync(cancellationToken);
            await _cache.SetAllAsync(flagList, cancellationToken);

            _lastRefresh = DateTime.UtcNow;
            _logger.LogInformation("Feature flags cache refreshed with {Count} flags", flagList.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing feature flags cache");
        }
    }

    public async Task<bool> CreateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _provider.CreateFlagAsync(flag, cancellationToken);
            if (result)
            {
                // Invalidate cache for this specific key and all flags
                await _cache.SetAsync(flag.Key, flag, cancellationToken);
                _logger.LogInformation("Created feature flag: {Key}", flag.Key);
            }
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating feature flag: {Key}", flag.Key);
            return false;
        }
    }

    public async Task<bool> UpdateFlagAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _provider.UpdateFlagAsync(flag, cancellationToken);
            if (result)
            {
                // Update cache for this specific key
                await _cache.SetAsync(flag.Key, flag, cancellationToken);
                _logger.LogInformation("Updated feature flag: {Key}", flag.Key);
            }
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating feature flag: {Key}", flag.Key);
            return false;
        }
    }

    public async Task<bool> DeleteFlagAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _provider.DeleteFlagAsync(key, cancellationToken);
            if (result)
            {
                // Remove from cache
                await _cache.RemoveAsync(key, cancellationToken);
                _logger.LogInformation("Deleted feature flag: {Key}", key);
            }
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting feature flag: {Key}", key);
            return false;
        }
    }

    private async Task EnsureCacheIsValid(CancellationToken cancellationToken)
    {
        if (DateTime.UtcNow - _lastRefresh > _cacheExpiration)
        {
            await RefreshCacheAsync(cancellationToken);
        }
    }
}
