using Flaggy.Models;
using FluentAssertions;

namespace Flaggy.Tests.Models;

public class FeatureFlagTests
{
    [Fact]
    public void FeatureFlag_CanBeCreatedWithAllProperties()
    {
        // Arrange & Act
        var flag = new FeatureFlag
        {
            Key = "test-feature",
            IsEnabled = true,
            Value = "test-value",
            Description = "Test description",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Assert
        flag.Key.Should().Be("test-feature");
        flag.IsEnabled.Should().BeTrue();
        flag.Value.Should().Be("test-value");
        flag.Description.Should().Be("Test description");
        flag.CreatedAt.Should().NotBeNull();
        flag.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void FeatureFlag_CanBeCreatedWithMinimalProperties()
    {
        // Arrange & Act
        var flag = new FeatureFlag
        {
            Key = "minimal-feature",
            IsEnabled = false
        };

        // Assert
        flag.Key.Should().Be("minimal-feature");
        flag.IsEnabled.Should().BeFalse();
        flag.Value.Should().BeNull();
        flag.Description.Should().BeNull();
        flag.CreatedAt.Should().BeNull();
        flag.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void FeatureFlag_DefaultValues()
    {
        // Arrange & Act
        var flag = new FeatureFlag { Key = "default-flag" };

        // Assert
        flag.Key.Should().Be("default-flag");
        flag.IsEnabled.Should().BeFalse();
        flag.Value.Should().BeNull();
        flag.Description.Should().BeNull();
        flag.CreatedAt.Should().BeNull();
        flag.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void FeatureFlag_SupportsNullableValue()
    {
        // Arrange & Act
        var flag = new FeatureFlag
        {
            Key = "null-value-flag",
            IsEnabled = true,
            Value = null
        };

        // Assert
        flag.Value.Should().BeNull();
    }

    [Fact]
    public void FeatureFlag_SupportsJsonValue()
    {
        // Arrange
        var jsonValue = "{\"threshold\": 100, \"enabled\": true}";

        // Act
        var flag = new FeatureFlag
        {
            Key = "json-flag",
            IsEnabled = true,
            Value = jsonValue
        };

        // Assert
        flag.Value.Should().Be(jsonValue);
    }

    [Fact]
    public void FeatureFlag_PropertiesAreMutable()
    {
        // Arrange
        var flag = new FeatureFlag
        {
            Key = "mutable-flag",
            IsEnabled = false,
            Value = "initial"
        };

        // Act
        flag.IsEnabled = true;
        flag.Value = "updated";
        flag.Description = "Updated description";

        // Assert
        flag.IsEnabled.Should().BeTrue();
        flag.Value.Should().Be("updated");
        flag.Description.Should().Be("Updated description");
    }
}
