using Flaggy.Abstractions;
using Flaggy.Models;
using Flaggy.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Flaggy.Tests.Services;

public class FeatureFlagServiceTests
{
    private readonly Mock<IFeatureFlagProvider> _providerMock;
    private readonly Mock<IFeatureFlagCache> _cacheMock;
    private readonly Mock<ILogger<FeatureFlagService>> _loggerMock;
    private readonly FeatureFlagService _service;

    public FeatureFlagServiceTests()
    {
        _providerMock = new Mock<IFeatureFlagProvider>();
        _cacheMock = new Mock<IFeatureFlagCache>();
        _loggerMock = new Mock<ILogger<FeatureFlagService>>();
        _service = new FeatureFlagService(_providerMock.Object, _cacheMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task IsEnabledAsync_WhenFlagExists_ReturnsCorrectValue()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "test-flag", IsEnabled = true };
        _cacheMock.Setup(x => x.GetAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);
        _providerMock.Setup(x => x.GetFlagAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(flag);

        // Act
        var result = await _service.IsEnabledAsync("test-flag");

        // Assert
        result.Should().BeTrue();
        _cacheMock.Verify(x => x.SetAsync("test-flag", flag, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task IsEnabledAsync_WhenFlagDoesNotExist_ReturnsFalse()
    {
        // Arrange
        _cacheMock.Setup(x => x.GetAsync("non-existent", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);
        _providerMock.Setup(x => x.GetFlagAsync("non-existent", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await _service.IsEnabledAsync("non-existent");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEnabledAsync_WhenFlagInCache_UsesCacheValue()
    {
        // Arrange
        var cachedFlag = new FeatureFlag { Key = "cached-flag", IsEnabled = true };
        _cacheMock.Setup(x => x.GetAsync("cached-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedFlag);

        // Act
        var result = await _service.IsEnabledAsync("cached-flag");

        // Assert
        result.Should().BeTrue();
        _providerMock.Verify(x => x.GetFlagAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetValueAsync_WhenFlagExists_ReturnsValue()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "test-flag", IsEnabled = true, Value = "test-value" };
        _cacheMock.Setup(x => x.GetAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);
        _providerMock.Setup(x => x.GetFlagAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(flag);

        // Act
        var result = await _service.GetValueAsync("test-flag");

        // Assert
        result.Should().Be("test-value");
    }

    [Fact]
    public async Task GetValueAsync_WhenFlagDoesNotExist_ReturnsNull()
    {
        // Arrange
        _cacheMock.Setup(x => x.GetAsync("non-existent", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);
        _providerMock.Setup(x => x.GetFlagAsync("non-existent", It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeatureFlag?)null);

        // Act
        var result = await _service.GetValueAsync("non-existent");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateFlagAsync_WhenSuccessful_InvalidatesCache()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "new-flag", IsEnabled = true };
        _providerMock.Setup(x => x.CreateFlagAsync(flag, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.CreateFlagAsync(flag);

        // Assert
        result.Should().BeTrue();
        _cacheMock.Verify(x => x.SetAsync("new-flag", flag, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateFlagAsync_WhenSuccessful_InvalidatesCache()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "update-flag", IsEnabled = false };
        _providerMock.Setup(x => x.UpdateFlagAsync(flag, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.UpdateFlagAsync(flag);

        // Assert
        result.Should().BeTrue();
        _cacheMock.Verify(x => x.SetAsync("update-flag", flag, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteFlagAsync_WhenSuccessful_InvalidatesCache()
    {
        // Arrange
        _providerMock.Setup(x => x.DeleteFlagAsync("delete-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.DeleteFlagAsync("delete-flag");

        // Assert
        result.Should().BeTrue();
        _cacheMock.Verify(x => x.RemoveAsync("delete-flag", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllFlagsAsync_ReturnsAllFlags()
    {
        // Arrange
        var flags = new List<FeatureFlag>
        {
            new() { Key = "flag1", IsEnabled = true },
            new() { Key = "flag2", IsEnabled = false }
        };
        _cacheMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<FeatureFlag>()); // First call returns empty, triggering refresh
        _providerMock.Setup(x => x.GetAllFlagsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(flags);
        _cacheMock.Setup(x => x.SetAllAsync(It.IsAny<List<FeatureFlag>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback(() =>
            {
                // After SetAllAsync, GetAllAsync should return the flags
                _cacheMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
                    .ReturnsAsync(flags);
            });

        // Act
        var result = await _service.GetAllFlagsAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().ContainSingle(f => f.Key == "flag1");
        result.Should().ContainSingle(f => f.Key == "flag2");
    }

    [Fact]
    public async Task RefreshCacheAsync_ClearsAllCacheAndReloads()
    {
        // Arrange
        var flags = new List<FeatureFlag>
        {
            new() { Key = "flag1", IsEnabled = true },
            new() { Key = "flag2", IsEnabled = false }
        };
        _providerMock.Setup(x => x.GetAllFlagsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(flags);

        // Act
        await _service.RefreshCacheAsync();

        // Assert
        _cacheMock.Verify(x => x.ClearAsync(It.IsAny<CancellationToken>()), Times.Once);
        _cacheMock.Verify(x => x.SetAllAsync(It.IsAny<List<FeatureFlag>>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
