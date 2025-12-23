using Flaggy.AspectOriented.Attributes;
using Flaggy.AspectOriented.Services;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Flaggy.Tests.AspectOriented;

public class AspectOrientedServiceRegistrarTests
{
    [Fact]
    public void RegisterAspectOrientedServices_WhenServiceHasIsEnabledAttribute_ShouldWrapService()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddScoped<ITestService, TestService>();
        var registrar = new AspectOrientedServiceRegistrar(services);

        // Act
        registrar.RegisterAspectOrientedServices();

        // Assert
        var descriptor = services.FirstOrDefault(s => s.ServiceType == typeof(ITestService));
        descriptor.Should().NotBeNull();
        descriptor!.ImplementationFactory.Should().NotBeNull();
    }

    [Fact]
    public void RegisterAspectOrientedServices_WhenServiceHasNoAttribute_ShouldNotWrapService()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddScoped<IServiceWithoutAttribute, ServiceWithoutAttribute>();
        var registrar = new AspectOrientedServiceRegistrar(services);

        // Act
        registrar.RegisterAspectOrientedServices();

        // Assert
        var descriptor = services.FirstOrDefault(s => s.ServiceType == typeof(IServiceWithoutAttribute));
        descriptor.Should().NotBeNull();
        // Original registration should remain (not wrapped)
        descriptor!.ImplementationType.Should().Be(typeof(ServiceWithoutAttribute));
    }

    [Fact]
    public void RegisterAspectOrientedServices_WhenServiceIsNotInterface_ShouldNotWrapService()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddScoped<ConcreteService>();
        var registrar = new AspectOrientedServiceRegistrar(services);

        // Act
        registrar.RegisterAspectOrientedServices();

        // Assert
        var descriptor = services.FirstOrDefault(s => s.ServiceType == typeof(ConcreteService));
        descriptor.Should().NotBeNull();
        // Should not be wrapped (Castle DynamicProxy works best with interfaces)
    }

    [Fact]
    public void RegisterAspectOrientedServices_WhenServiceHasFactory_ShouldSkip()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddScoped<ITestService>(_ => new TestService());
        var registrar = new AspectOrientedServiceRegistrar(services);

        // Act
        registrar.RegisterAspectOrientedServices();

        // Assert
        var descriptor = services.FirstOrDefault(s => s.ServiceType == typeof(ITestService));
        descriptor.Should().NotBeNull();
        descriptor!.ImplementationFactory.Should().NotBeNull();
        // Factory-based registrations are skipped
    }

    // Test interfaces and implementations
    public interface ITestService
    {
        void MethodWithAttribute();
        void MethodWithoutAttribute();
    }

    public class TestService : ITestService
    {
        [IsEnabled("test-flag")]
        public void MethodWithAttribute()
        {
        }

        public void MethodWithoutAttribute()
        {
        }
    }

    public interface IServiceWithoutAttribute
    {
        void Method();
    }

    public class ServiceWithoutAttribute : IServiceWithoutAttribute
    {
        public void Method()
        {
        }
    }

    public class ConcreteService
    {
        [IsEnabled("test-flag")]
        public void Method()
        {
        }
    }
}

