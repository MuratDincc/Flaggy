using System.Text.Json;
using Flaggy.Abstractions;
using Flaggy.Models;
using StackExchange.Redis;

namespace Flaggy.Caching;

/// <summary>
/// Redis cache implementation for feature flags
/// </summary>
public class RedisCacheFeatureFlagCache : IFeatureFlagCache
{
    private readonly IDatabase _database;
    private readonly TimeSpan _expiration;
    private const string KeyPrefix = "flaggy:flag:";
    private const string AllFlagsCacheKey = "flaggy:all-flags";
    private const string KeySetKey = "flaggy:keys";

    public RedisCacheFeatureFlagCache(IConnectionMultiplexer connection, TimeSpan? expiration = null, int database = 0)
    {
        if (connection == null)
            throw new ArgumentNullException(nameof(connection));

        _database = connection.GetDatabase(database);
        _expiration = expiration ?? TimeSpan.FromMinutes(5);
    }

    public async Task<FeatureFlag?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var redisKey = GetRedisKey(key);
        var value = await _database.StringGetAsync(redisKey);

        if (value.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<FeatureFlag>(value.ToString());
    }

    public async Task SetAsync(string key, FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        var redisKey = GetRedisKey(key);
        var json = JsonSerializer.Serialize(flag);

        await _database.StringSetAsync(redisKey, json, _expiration);
        await _database.SetAddAsync(KeySetKey, key);

        // Invalidate all flags cache
        await _database.KeyDeleteAsync(AllFlagsCacheKey);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var redisKey = GetRedisKey(key);
        await _database.KeyDeleteAsync(redisKey);
        await _database.SetRemoveAsync(KeySetKey, key);

        // Invalidate all flags cache
        await _database.KeyDeleteAsync(AllFlagsCacheKey);
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        // Get all keys
        var keys = await _database.SetMembersAsync(KeySetKey);

        if (keys.Length > 0)
        {
            var redisKeys = keys.Select(k => (RedisKey)GetRedisKey(k.ToString())).ToArray();
            await _database.KeyDeleteAsync(redisKeys);
        }

        await _database.KeyDeleteAsync(KeySetKey);
        await _database.KeyDeleteAsync(AllFlagsCacheKey);
    }

    public async Task SetAllAsync(IEnumerable<FeatureFlag> flags, CancellationToken cancellationToken = default)
    {
        var flagList = flags.ToList();

        // Cache individual flags
        var batch = _database.CreateBatch();
        var tasks = new List<Task>();

        foreach (var flag in flagList)
        {
            var redisKey = GetRedisKey(flag.Key);
            var json = JsonSerializer.Serialize(flag);
            tasks.Add(batch.StringSetAsync(redisKey, json, _expiration));
            tasks.Add(batch.SetAddAsync(KeySetKey, flag.Key));
        }

        // Cache all flags collection
        var allFlagsJson = JsonSerializer.Serialize(flagList);
        tasks.Add(batch.StringSetAsync(AllFlagsCacheKey, allFlagsJson, _expiration));

        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task<IEnumerable<FeatureFlag>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var value = await _database.StringGetAsync(AllFlagsCacheKey);

        if (value.IsNullOrEmpty)
            return Array.Empty<FeatureFlag>();

        var flags = JsonSerializer.Deserialize<List<FeatureFlag>>(value.ToString());
        return flags ?? (IEnumerable<FeatureFlag>)Array.Empty<FeatureFlag>();
    }

    private static string GetRedisKey(string key)
    {
        return $"{KeyPrefix}{key}";
    }
}
