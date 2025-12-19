using Flaggy.Models;
using Flaggy.Providers;
using FluentAssertions;

namespace Flaggy.Tests.Providers;

public class InMemoryFeatureFlagProviderTests : IDisposable
{
    private readonly InMemoryFeatureFlagProvider _provider;
    private readonly string _testFilePath;

    public InMemoryFeatureFlagProviderTests()
    {
        _testFilePath = Path.Combine(Path.GetTempPath(), $"flaggy-test-{Guid.NewGuid()}.json");
        _provider = new InMemoryFeatureFlagProvider(_testFilePath);
    }

    public void Dispose()
    {
        if (File.Exists(_testFilePath))
        {
            File.Delete(_testFilePath);
        }
    }

    [Fact]
    public async Task CreateFlagAsync_WhenFlagIsNew_ReturnsTrue()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "new-flag", IsEnabled = true };

        // Act
        var result = await _provider.CreateFlagAsync(flag);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task CreateFlagAsync_WhenFlagExists_ReturnsFalse()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "duplicate-flag", IsEnabled = true };
        await _provider.CreateFlagAsync(flag);

        // Act
        var result = await _provider.CreateFlagAsync(flag);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetFlagAsync_WhenFlagExists_ReturnsFlag()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "existing-flag", IsEnabled = true, Description = "Test flag" };
        await _provider.CreateFlagAsync(flag);

        // Act
        var result = await _provider.GetFlagAsync("existing-flag");

        // Assert
        result.Should().NotBeNull();
        result!.Key.Should().Be("existing-flag");
        result.IsEnabled.Should().BeTrue();
        result.Description.Should().Be("Test flag");
    }

    [Fact]
    public async Task GetFlagAsync_WhenFlagDoesNotExist_ReturnsNull()
    {
        // Act
        var result = await _provider.GetFlagAsync("non-existent");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateFlagAsync_WhenFlagExists_ReturnsTrue()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "update-flag", IsEnabled = true, Value = "initial" };
        await _provider.CreateFlagAsync(flag);

        flag.IsEnabled = false;
        flag.Value = "updated";

        // Act
        var result = await _provider.UpdateFlagAsync(flag);

        // Assert
        result.Should().BeTrue();
        var updated = await _provider.GetFlagAsync("update-flag");
        updated!.IsEnabled.Should().BeFalse();
        updated.Value.Should().Be("updated");
    }

    [Fact]
    public async Task UpdateFlagAsync_WhenFlagDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "non-existent", IsEnabled = true };

        // Act
        var result = await _provider.UpdateFlagAsync(flag);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFlagAsync_WhenFlagExists_ReturnsTrue()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "delete-flag", IsEnabled = true };
        await _provider.CreateFlagAsync(flag);

        // Act
        var result = await _provider.DeleteFlagAsync("delete-flag");

        // Assert
        result.Should().BeTrue();
        var deleted = await _provider.GetFlagAsync("delete-flag");
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task DeleteFlagAsync_WhenFlagDoesNotExist_ReturnsFalse()
    {
        // Act
        var result = await _provider.DeleteFlagAsync("non-existent");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetAllFlagsAsync_ReturnsAllFlags()
    {
        // Arrange
        await _provider.CreateFlagAsync(new FeatureFlag { Key = "flag1", IsEnabled = true });
        await _provider.CreateFlagAsync(new FeatureFlag { Key = "flag2", IsEnabled = false });
        await _provider.CreateFlagAsync(new FeatureFlag { Key = "flag3", IsEnabled = true });

        // Act
        var result = await _provider.GetAllFlagsAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(f => f.Key == "flag1");
        result.Should().Contain(f => f.Key == "flag2");
        result.Should().Contain(f => f.Key == "flag3");
    }

    [Fact]
    public async Task GetAllFlagsAsync_WhenNoFlags_ReturnsEmptyList()
    {
        // Act
        var result = await _provider.GetAllFlagsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateFlagAsync_SetsCreatedAndUpdatedDates()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "date-flag", IsEnabled = true };

        // Act
        await _provider.CreateFlagAsync(flag);
        var result = await _provider.GetFlagAsync("date-flag");

        // Assert
        result!.CreatedAt.Should().NotBeNull();
        result.UpdatedAt.Should().NotBeNull();
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task UpdateFlagAsync_UpdatesUpdatedDate()
    {
        // Arrange
        var flag = new FeatureFlag { Key = "update-date-flag", IsEnabled = true };
        await _provider.CreateFlagAsync(flag);
        var created = await _provider.GetFlagAsync("update-date-flag");
        var originalUpdatedAt = created!.UpdatedAt;

        await Task.Delay(10); // Small delay to ensure different timestamp

        flag.IsEnabled = false;

        // Act
        await _provider.UpdateFlagAsync(flag);
        var updated = await _provider.GetFlagAsync("update-date-flag");

        // Assert
        updated!.UpdatedAt.Should().BeAfter(originalUpdatedAt!.Value);
    }
}
