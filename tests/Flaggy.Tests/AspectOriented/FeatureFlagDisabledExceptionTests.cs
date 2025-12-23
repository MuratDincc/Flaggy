using Flaggy.AspectOriented.Exceptions;
using FluentAssertions;

namespace Flaggy.Tests.AspectOriented;

public class FeatureFlagDisabledExceptionTests
{
    [Fact]
    public void Constructor_WithFlagKey_ShouldSetProperties()
    {
        // Act
        var exception = new FeatureFlagDisabledException("test-flag");

        // Assert
        exception.FlagKey.Should().Be("test-flag");
        exception.Message.Should().Contain("test-flag");
        exception.Message.Should().Contain("disabled");
    }

    [Fact]
    public void Constructor_WithFlagKeyAndMessage_ShouldSetCustomMessage()
    {
        // Act
        var exception = new FeatureFlagDisabledException("test-flag", "Custom error message");

        // Assert
        exception.FlagKey.Should().Be("test-flag");
        exception.Message.Should().Be("Custom error message");
    }

    [Fact]
    public void Exception_ShouldBeInvalidOperationException()
    {
        // Act
        var exception = new FeatureFlagDisabledException("test-flag");

        // Assert
        exception.Should().BeAssignableTo<InvalidOperationException>();
    }
}

