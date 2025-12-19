using System.Collections.Concurrent;
using Flaggy.Abstractions;
using Flaggy.Models;
using Microsoft.Extensions.Caching.Memory;

namespace Flaggy.Caching;

/// <summary>
/// In-memory cache implementation for feature flags using IMemoryCache
/// </summary>
public class MemoryCacheFeatureFlagCache : IFeatureFlagCache
{
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _expiration;
    private readonly ConcurrentDictionary<string, bool> _keys = new();
    private const string AllFlagsCacheKey = "__FLAGGY_ALL_FLAGS__";

    public MemoryCacheFeatureFlagCache(IMemoryCache cache, TimeSpan? expiration = null)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _expiration = expiration ?? TimeSpan.FromMinutes(5);
    }

    public Task<FeatureFlag?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        _cache.TryGetValue<FeatureFlag>(key, out var flag);
        return Task.FromResult(flag);
    }

    public Task SetAsync(string key, FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = _expiration
        };

        _cache.Set(key, flag, options);
        _keys.TryAdd(key, true);

        // Invalidate all flags cache when a single flag is updated
        _cache.Remove(AllFlagsCacheKey);

        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _cache.Remove(key);
        _keys.TryRemove(key, out _);

        // Invalidate all flags cache
        _cache.Remove(AllFlagsCacheKey);

        return Task.CompletedTask;
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        foreach (var key in _keys.Keys.ToList())
        {
            _cache.Remove(key);
        }
        _keys.Clear();
        _cache.Remove(AllFlagsCacheKey);

        return Task.CompletedTask;
    }

    public Task SetAllAsync(IEnumerable<FeatureFlag> flags, CancellationToken cancellationToken = default)
    {
        var flagList = flags.ToList();
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = _expiration
        };

        // Cache individual flags
        foreach (var flag in flagList)
        {
            _cache.Set(flag.Key, flag, options);
            _keys.TryAdd(flag.Key, true);
        }

        // Cache all flags collection
        _cache.Set(AllFlagsCacheKey, flagList, options);

        return Task.CompletedTask;
    }

    public Task<IEnumerable<FeatureFlag>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue<List<FeatureFlag>>(AllFlagsCacheKey, out var allFlags) && allFlags != null)
        {
            return Task.FromResult<IEnumerable<FeatureFlag>>(allFlags);
        }

        return Task.FromResult<IEnumerable<FeatureFlag>>(Array.Empty<FeatureFlag>());
    }
}
