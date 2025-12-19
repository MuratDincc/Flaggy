using Flaggy.Caching;
using Flaggy.Models;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;

namespace Flaggy.Tests.Caching;

public class MemoryCacheFeatureFlagCacheTests
{
    private readonly IMemoryCache _memoryCache;
    private readonly MemoryCacheFeatureFlagCache _cache;

    public MemoryCacheFeatureFlagCacheTests()
    {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _cache = new MemoryCacheFeatureFlagCache(_memoryCache, TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task SetAsync_StoresFlagInCache()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "test-flag", IsEnabled = true };

        // Act
        await _cache.SetAsync("test-flag", flag);
        var result = await _cache.GetAsync("test-flag");

        // Assert
        result.Should().NotBeNull();
        result!.Key.Should().Be("test-flag");
        result.IsEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task GetAsync_WhenFlagNotInCache_ReturnsNull()
    {
        // Act
        var result = await _cache.GetAsync("non-existent");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task RemoveAsync_RemovesFlagFromCache()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "remove-flag", IsEnabled = true };
        await _cache.SetAsync("remove-flag", flag);

        // Act
        await _cache.RemoveAsync("remove-flag");
        var result = await _cache.GetAsync("remove-flag");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task ClearAsync_RemovesAllFlags()
    {
        // Arrange
        await _cache.SetAsync("flag1", new FeatureFlag { Key = "flag1", IsEnabled = true });
        await _cache.SetAsync("flag2", new FeatureFlag { Key = "flag2", IsEnabled = false });
        await _cache.SetAsync("flag3", new FeatureFlag { Key = "flag3", IsEnabled = true });

        // Act
        await _cache.ClearAsync();

        // Assert
        (await _cache.GetAsync("flag1")).Should().BeNull();
        (await _cache.GetAsync("flag2")).Should().BeNull();
        (await _cache.GetAsync("flag3")).Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllCachedFlags()
    {
        // Arrange
        var flags = new List<FeatureFlag>
        {
            new() { Key = "flag1", IsEnabled = true },
            new() { Key = "flag2", IsEnabled = false }
        };
        await _cache.SetAllAsync(flags);

        // Act
        var result = await _cache.GetAllAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(f => f.Key == "flag1");
        result.Should().Contain(f => f.Key == "flag2");
    }

    [Fact]
    public async Task GetAllAsync_WhenNoCachedFlags_ReturnsEmptyList()
    {
        // Act
        var result = await _cache.GetAllAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task SetAsync_UpdatesExistingFlag()
    {
        // Arrange
        var flag1 = new FeatureFlag { Key = "update-flag", IsEnabled = true, Value = "old" };
        await _cache.SetAsync("update-flag", flag1);

        var flag2 = new FeatureFlag { Key = "update-flag", IsEnabled = false, Value = "new" };

        // Act
        await _cache.SetAsync("update-flag", flag2);
        var result = await _cache.GetAsync("update-flag");

        // Assert
        result.Should().NotBeNull();
        result!.IsEnabled.Should().BeFalse();
        result.Value.Should().Be("new");
    }

    [Fact]
    public async Task Cache_RespectsExpiration()
    {
        // Arrange
        var shortCache = new MemoryCacheFeatureFlagCache(_memoryCache, TimeSpan.FromMilliseconds(100));
        var flag = new FeatureFlag { Key = "expire-flag", IsEnabled = true };

        // Act
        await shortCache.SetAsync("expire-flag", flag);
        var immediate = await shortCache.GetAsync("expire-flag");

        await Task.Delay(150); // Wait for expiration

        var expired = await shortCache.GetAsync("expire-flag");

        // Assert
        immediate.Should().NotBeNull();
        expired.Should().BeNull();
    }
}
