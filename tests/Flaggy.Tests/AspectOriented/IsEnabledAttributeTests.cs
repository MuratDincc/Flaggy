using Flaggy.AspectOriented.Attributes;
using FluentAssertions;

namespace Flaggy.Tests.AspectOriented;

public class IsEnabledAttributeTests
{
    [Fact]
    public void Constructor_WithValidKey_ShouldSetFlagKey()
    {
        // Act
        var attribute = new IsEnabledAttribute("test-flag");

        // Assert
        attribute.FlagKey.Should().Be("test-flag");
        attribute.Behavior.Should().Be(FeatureFlagDisabledBehavior.ThrowException);
    }

    [Fact]
    public void Constructor_WithEmptyKey_ShouldThrowArgumentException()
    {
        // Act & Assert
        var act = () => new IsEnabledAttribute("");
        act.Should().Throw<ArgumentException>()
            .WithMessage("Flag key cannot be null or empty*");
    }

    [Fact]
    public void Constructor_WithWhitespaceKey_ShouldThrowArgumentException()
    {
        // Act & Assert
        var act = () => new IsEnabledAttribute("   ");
        act.Should().Throw<ArgumentException>()
            .WithMessage("Flag key cannot be null or empty*");
    }

    [Fact]
    public void Constructor_WithNullKey_ShouldThrowArgumentException()
    {
        // Act & Assert
        var act = () => new IsEnabledAttribute(null!);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Behavior_ShouldDefaultToThrowException()
    {
        // Arrange
        var attribute = new IsEnabledAttribute("test-flag");

        // Assert
        attribute.Behavior.Should().Be(FeatureFlagDisabledBehavior.ThrowException);
    }

    [Fact]
    public void Behavior_CanBeSetToReturnDefault()
    {
        // Arrange
        var attribute = new IsEnabledAttribute("test-flag")
        {
            Behavior = FeatureFlagDisabledBehavior.ReturnDefault
        };

        // Assert
        attribute.Behavior.Should().Be(FeatureFlagDisabledBehavior.ReturnDefault);
    }

    [Fact]
    public void Behavior_CanBeSetToReturnCustomDefault()
    {
        // Arrange
        var attribute = new IsEnabledAttribute("test-flag")
        {
            Behavior = FeatureFlagDisabledBehavior.ReturnCustomDefault,
            CustomDefaultValue = "100"
        };

        // Assert
        attribute.Behavior.Should().Be(FeatureFlagDisabledBehavior.ReturnCustomDefault);
        attribute.CustomDefaultValue.Should().Be("100");
    }

    [Fact]
    public void ExceptionMessage_CanBeSet()
    {
        // Arrange
        var attribute = new IsEnabledAttribute("test-flag")
        {
            ExceptionMessage = "Custom error message"
        };

        // Assert
        attribute.ExceptionMessage.Should().Be("Custom error message");
    }

    [Fact]
    public void CustomDefaultValue_CanBeSet()
    {
        // Arrange
        var attribute = new IsEnabledAttribute("test-flag")
        {
            Behavior = FeatureFlagDisabledBehavior.ReturnCustomDefault,
            CustomDefaultValue = "42"
        };

        // Assert
        attribute.CustomDefaultValue.Should().Be("42");
    }
}

