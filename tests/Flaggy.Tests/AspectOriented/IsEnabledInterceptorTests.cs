using Castle.DynamicProxy;
using Flaggy.Abstractions;
using Flaggy.AspectOriented.Attributes;
using Flaggy.AspectOriented.Exceptions;
using Flaggy.AspectOriented.Interceptors;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Flaggy.Tests.AspectOriented;

public class IsEnabledInterceptorTests
{
    private readonly Mock<IFeatureFlagService> _flagServiceMock;
    private readonly Mock<ILogger<IsEnabledInterceptor>> _loggerMock;
    private readonly IsEnabledInterceptor _interceptor;
    private readonly ProxyGenerator _proxyGenerator;

    public IsEnabledInterceptorTests()
    {
        _flagServiceMock = new Mock<IFeatureFlagService>();
        _loggerMock = new Mock<ILogger<IsEnabledInterceptor>>();
        _interceptor = new IsEnabledInterceptor(_flagServiceMock.Object, _loggerMock.Object);
        _proxyGenerator = new ProxyGenerator();
    }

    [Fact]
    public void Intercept_WhenMethodHasNoAttribute_ShouldProceedNormally()
    {
        // Arrange
        var target = new TestService();
        var proxy = _proxyGenerator.CreateInterfaceProxyWithTarget<ITestService>(
            target, _interceptor);

        // Act
        var act = () => proxy.MethodWithoutAttribute();

        // Assert
        act.Should().NotThrow();
        _flagServiceMock.Verify(x => x.IsEnabledAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Intercept_WhenFlagIsEnabled_ShouldProceedNormally()
    {
        // Arrange
        _flagServiceMock.Setup(x => x.IsEnabledAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var target = new TestService();
        var proxy = _proxyGenerator.CreateInterfaceProxyWithTarget<ITestService>(
            target, _interceptor);

        // Act
        var act = () => proxy.MethodWithAttribute();

        // Assert
        act.Should().NotThrow();
        _flagServiceMock.Verify(x => x.IsEnabledAsync("test-flag", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Intercept_WhenFlagIsDisabled_WithThrowExceptionBehavior_ShouldThrowException()
    {
        // Arrange
        _flagServiceMock.Setup(x => x.IsEnabledAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var target = new TestService();
        var proxy = _proxyGenerator.CreateInterfaceProxyWithTarget<ITestService>(
            target, _interceptor);

        // Act
        var act = () => proxy.MethodWithAttribute();

        // Assert
        act.Should().Throw<FeatureFlagDisabledException>()
            .Which.FlagKey.Should().Be("test-flag");
    }

    [Fact]
    public void Intercept_WhenFlagIsDisabled_WithReturnDefaultBehavior_ShouldReturnDefault()
    {
        // Arrange
        _flagServiceMock.Setup(x => x.IsEnabledAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var target = new TestService();
        var proxy = _proxyGenerator.CreateInterfaceProxyWithTarget<ITestService>(
            target, _interceptor);

        // Act
        var result = proxy.MethodWithReturnDefault();

        // Assert
        result.Should().Be(0); // Default for int
    }

    [Fact]
    public async Task Intercept_WhenFlagIsDisabled_WithReturnDefaultBehavior_ForTask_ShouldReturnCompletedTask()
    {
        // Arrange
        _flagServiceMock.Setup(x => x.IsEnabledAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var target = new TestService();
        var proxy = _proxyGenerator.CreateInterfaceProxyWithTarget<ITestService>(
            target, _interceptor);

        // Act
        var result = await proxy.MethodWithReturnDefaultTask();

        // Assert
        result.Should().Be(0); // Default for int
    }

    [Fact]
    public void Intercept_WhenFlagIsDisabled_WithReturnCustomDefault_ShouldReturnCustomValue()
    {
        // Arrange
        _flagServiceMock.Setup(x => x.IsEnabledAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var target = new TestService();
        var proxy = _proxyGenerator.CreateInterfaceProxyWithTarget<ITestService>(
            target, _interceptor);

        // Act
        var result = proxy.MethodWithCustomDefault();

        // Assert
        result.Should().Be(100); // Custom default value
    }

    [Fact]
    public void Intercept_WhenFlagIsDisabled_WithCustomExceptionMessage_ShouldThrowWithCustomMessage()
    {
        // Arrange
        _flagServiceMock.Setup(x => x.IsEnabledAsync("test-flag", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var target = new TestService();
        var proxy = _proxyGenerator.CreateInterfaceProxyWithTarget<ITestService>(
            target, _interceptor);

        // Act
        var act = () => proxy.MethodWithCustomExceptionMessage();

        // Assert
        act.Should().Throw<FeatureFlagDisabledException>()
            .Which.Message.Should().Contain("Custom error message");
    }

    // Test interfaces and implementations
    public interface ITestService
    {
        void MethodWithoutAttribute();
        void MethodWithAttribute();
        int MethodWithReturnDefault();
        Task<int> MethodWithReturnDefaultTask();
        int MethodWithCustomDefault();
        void MethodWithCustomExceptionMessage();
    }

    public class TestService : ITestService
    {
        public void MethodWithoutAttribute()
        {
        }

        [IsEnabled("test-flag")]
        public void MethodWithAttribute()
        {
        }

        [IsEnabled("test-flag", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
        public int MethodWithReturnDefault()
        {
            return 42;
        }

        [IsEnabled("test-flag", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
        public Task<int> MethodWithReturnDefaultTask()
        {
            return Task.FromResult(42);
        }

        [IsEnabled("test-flag",
            Behavior = FeatureFlagDisabledBehavior.ReturnCustomDefault,
            CustomDefaultValue = "100")]
        public int MethodWithCustomDefault()
        {
            return 42;
        }

        [IsEnabled("test-flag", ExceptionMessage = "Custom error message")]
        public void MethodWithCustomExceptionMessage()
        {
        }
    }
}
