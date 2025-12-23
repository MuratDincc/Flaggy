using Flaggy.Abstractions;
using Flaggy.AspectOriented.Attributes;
using Flaggy.AspectOriented.Exceptions;
using Flaggy.AspectOriented.Interceptors;
using Flaggy.AspectOriented.Services;
using Flaggy.Providers;
using Flaggy.Services;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Flaggy.Tests.AspectOriented;

public class AspectOrientedIntegrationTests
{
    [Fact]
    public async Task FullIntegration_WithEnabledFlag_ShouldExecuteMethod()
    {
        // Arrange
        var services = new ServiceCollection();
        var provider = new InMemoryFeatureFlagProvider();

        // Create and enable flag
        var flag = new Flaggy.Models.FeatureFlag
        {
            Key = "test-feature",
            IsEnabled = true
        };
        await provider.CreateFlagAsync(flag);

        // Setup Flaggy
        services.AddSingleton<IFeatureFlagProvider>(provider);
        services.AddMemoryCache();
        services.AddLogging(); // Add logging services
        services.AddSingleton<IFeatureFlagCache>(sp =>
        {
            var cache = sp.GetRequiredService<IMemoryCache>();
            return new Flaggy.Caching.MemoryCacheFeatureFlagCache(cache, TimeSpan.FromMinutes(5));
        });
        services.AddSingleton<IFeatureFlagService>(sp =>
        {
            var flagProvider = sp.GetRequiredService<IFeatureFlagProvider>();
            var flagCache = sp.GetRequiredService<IFeatureFlagCache>();
            var logger = sp.GetRequiredService<ILogger<FeatureFlagService>>();
            return new FeatureFlagService(flagProvider, flagCache, logger);
        });

        // Setup Aspect-Oriented
        services.AddScoped<IsEnabledInterceptor>(sp =>
        {
            var flagService = sp.GetRequiredService<IFeatureFlagService>();
            var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger<IsEnabledInterceptor>();
            return new IsEnabledInterceptor(flagService, logger);
        });

        // Register test service
        services.AddScoped<ITestService, TestService>();

        // Register registrar and finalize
        var registrar = new AspectOrientedServiceRegistrar(services);
        registrar.RegisterAspectOrientedServices();

        var serviceProvider = services.BuildServiceProvider();

        // Act
        var testService = serviceProvider.GetRequiredService<ITestService>();
        var result = testService.GetValue();

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public async Task FullIntegration_WithAsyncMethod_ShouldWork()
    {
        // Arrange
        var services = new ServiceCollection();
        var provider = new InMemoryFeatureFlagProvider();

        var flag = new Flaggy.Models.FeatureFlag
        {
            Key = "async-feature",
            IsEnabled = true
        };
        await provider.CreateFlagAsync(flag);

        services.AddSingleton<IFeatureFlagProvider>(provider);
        services.AddMemoryCache();
        services.AddLogging(); // Add logging services
        services.AddSingleton<IFeatureFlagCache>(sp =>
        {
            var cache = sp.GetRequiredService<IMemoryCache>();
            return new Flaggy.Caching.MemoryCacheFeatureFlagCache(cache, TimeSpan.FromMinutes(5));
        });
        services.AddSingleton<IFeatureFlagService>(sp =>
        {
            var flagProvider = sp.GetRequiredService<IFeatureFlagProvider>();
            var flagCache = sp.GetRequiredService<IFeatureFlagCache>();
            var logger = sp.GetRequiredService<ILogger<FeatureFlagService>>();
            return new FeatureFlagService(flagProvider, flagCache, logger);
        });

        services.AddScoped<IsEnabledInterceptor>(sp =>
        {
            var flagService = sp.GetRequiredService<IFeatureFlagService>();
            var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger<IsEnabledInterceptor>();
            return new IsEnabledInterceptor(flagService, logger);
        });

        services.AddScoped<ITestAsyncService, TestAsyncService>();

        var registrar = new AspectOrientedServiceRegistrar(services);
        registrar.RegisterAspectOrientedServices();

        var serviceProvider = services.BuildServiceProvider();

        // Act
        var testService = serviceProvider.GetRequiredService<ITestAsyncService>();
        var result = await testService.GetValueAsync();

        // Assert
        result.Should().Be(100);
    }

    // Test interfaces and implementations
    public interface ITestService
    {
        [IsEnabled("test-feature")]
        int GetValue();
    }

    public class TestService : ITestService
    {
        public int GetValue()
        {
            return 42;
        }
    }

    public interface ITestServiceWithDefault
    {
        [IsEnabled("test-feature", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
        int GetValue();
    }

    public class TestServiceWithDefault : ITestServiceWithDefault
    {
        public int GetValue()
        {
            return 42;
        }
    }

    public interface ITestAsyncService
    {
        [IsEnabled("async-feature")]
        Task<int> GetValueAsync();
    }

    public class TestAsyncService : ITestAsyncService
    {
        public async Task<int> GetValueAsync()
        {
            await Task.Delay(10);
            return 100;
        }
    }
}

