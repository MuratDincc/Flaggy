using Castle.DynamicProxy;
using Flaggy.AspectOriented.Attributes;
using Flaggy.AspectOriented.Interceptors;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Flaggy.AspectOriented.Services;

/// <summary>
/// Service that registers aspect-oriented proxies for services with IsEnabled attributes
/// </summary>
public class AspectOrientedServiceRegistrar
{
    private readonly IServiceCollection _services;
    private readonly ProxyGenerator _proxyGenerator;

    /// <summary>
    /// Initializes a new instance of the AspectOrientedServiceRegistrar class
    /// </summary>
    /// <param name="services">The service collection to register proxies</param>
    public AspectOrientedServiceRegistrar(IServiceCollection services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _proxyGenerator = new ProxyGenerator();
    }

    /// <summary>
    /// Scans and registers aspect-oriented proxies for all services that have methods with IsEnabled attributes
    /// </summary>
    public void RegisterAspectOrientedServices()
    {
        // Get all service descriptors
        var serviceDescriptors = _services.ToList();

        foreach (var descriptor in serviceDescriptors)
        {
            // Skip if already a proxy or if it's a factory/delegate registration
            if (descriptor.ImplementationFactory != null || descriptor.ImplementationInstance != null)
            {
                continue;
            }

            var serviceType = descriptor.ServiceType;
            var implementationType = descriptor.ImplementationType;

            // Only process interface-based services with concrete implementations
            if (serviceType == null || implementationType == null)
            {
                continue;
            }

            // Check if the service type (interface) or implementation type has any methods with IsEnabled attribute
            // We check both because attributes can be on interface methods or implementation methods
            if (!HasIsEnabledAttribute(serviceType) && !HasIsEnabledAttribute(implementationType))
            {
                continue;
            }

            // Skip if service type is not an interface (Castle DynamicProxy works best with interfaces)
            if (!serviceType.IsInterface)
            {
                continue;
            }

            // Remove the original registration
            _services.Remove(descriptor);

            // Register the proxy factory
            var lifetime = descriptor.Lifetime;
            RegisterProxyService(serviceType, implementationType, lifetime);
        }
    }

    private bool HasIsEnabledAttribute(Type type)
    {
        // Check all public methods (including inherited ones)
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);

        foreach (var method in methods)
        {
            if (method.GetCustomAttribute<IsEnabledAttribute>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private void RegisterProxyService(Type serviceType, Type implementationType, ServiceLifetime lifetime)
    {
        switch (lifetime)
        {
            case ServiceLifetime.Singleton:
                _services.AddSingleton(serviceType, serviceProvider =>
                {
                    var instance = ActivatorUtilities.CreateInstance(serviceProvider, implementationType);
                    var interceptor = serviceProvider.GetRequiredService<IsEnabledInterceptor>();
                    return _proxyGenerator.CreateInterfaceProxyWithTarget(serviceType, instance, interceptor);
                });
                break;

            case ServiceLifetime.Scoped:
                _services.AddScoped(serviceType, serviceProvider =>
                {
                    var instance = ActivatorUtilities.CreateInstance(serviceProvider, implementationType);
                    var interceptor = serviceProvider.GetRequiredService<IsEnabledInterceptor>();
                    return _proxyGenerator.CreateInterfaceProxyWithTarget(serviceType, instance, interceptor);
                });
                break;

            case ServiceLifetime.Transient:
                _services.AddTransient(serviceType, serviceProvider =>
                {
                    var instance = ActivatorUtilities.CreateInstance(serviceProvider, implementationType);
                    var interceptor = serviceProvider.GetRequiredService<IsEnabledInterceptor>();
                    return _proxyGenerator.CreateInterfaceProxyWithTarget(serviceType, instance, interceptor);
                });
                break;
        }
    }
}

