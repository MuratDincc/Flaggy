# Flaggy

A simple, fast, and modular feature flag library for .NET that helps you manage feature toggles with ease.

## 🚀 Features

- **Simple & Fast**: Minimal overhead with efficient caching strategies
- **Multiple Providers**: Support for MySQL, PostgreSQL, MS SQL Server, MongoDB, and InMemory (with JSON persistence)
- **Flexible Caching**: Built-in support for MemoryCache and Redis with automatic cache invalidation
- **Auto-Migration**: Automatic database schema creation and version management
- **Flag Values**: Store typed values (string, int, double, etc.) in flags, not just on/off states
- **Beautiful Dashboard**: Web UI for managing feature flags with secure authentication
- **User Management**: Built-in user management with BCrypt password hashing
- **Programmatic API**: Full CRUD operations with extension methods and fluent API
- **Aspect-Oriented Programming**: Declarative feature flags using Castle DynamicProxy
- **Easy Integration**: Simple configuration with dependency injection
- **Production Ready**: Built with best practices and performance in mind

## 🛠️ Requirements

- .NET 9.0 or later
- One of the supported databases (MySQL, PostgreSQL, MS SQL Server, MongoDB) or use InMemory provider

## 📦 Packages

### Core Package
```bash
dotnet add package Flaggy
```

### Provider Packages
```bash
# MySQL Provider
dotnet add package Flaggy.Provider.MySQL

# PostgreSQL Provider
dotnet add package Flaggy.Provider.PostgreSQL

# MS SQL Server Provider
dotnet add package Flaggy.Provider.MsSql

# MongoDB Provider
dotnet add package Flaggy.Provider.MongoDB
```

### Aspect-Oriented Programming Package
```bash
# Aspect-Oriented Programming Support
dotnet add package Flaggy.AspectOriented
```

## 💡 Quick Start

```csharp
using Flaggy.Extensions;

// 1. Configure Flaggy with a provider
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(
        connectionString: "Host=localhost;Database=myapp;Username=postgres;Password=pass"
    );
});

var app = builder.Build();

// 2. Add UI Dashboard (optional)
app.UseFlaggyUI();

// 3. Use feature flags in your code
app.MapGet("/api/products", async (IFeatureFlagService flagService) =>
{
    if (await flagService.IsFlagEnabledAsync("new-product-ui"))
    {
        return Results.Ok("New UI is enabled!");
    }
    return Results.Ok("Using legacy UI");
});

app.Run();
```

## 🎯 Use Cases

Flaggy is perfect for:

- **Feature Toggles**: Enable/disable features without redeployment
- **A/B Testing**: Test different versions of features with different user groups
- **Gradual Rollouts**: Gradually roll out new features to production
- **Kill Switches**: Quickly disable problematic features in production
- **Configuration Management**: Manage configuration values dynamically
- **Maintenance Mode**: Control application behavior during maintenance
- **Dark Launches**: Deploy features in production but keep them disabled

## 📚 Documentation Structure

### Getting Started

- [Introduction](getting-started/introduction.md) - Learn about Flaggy and its benefits
- [Installation](getting-started/installation.md) - Install and configure Flaggy
- [Basic Usage](getting-started/basic-usage.md) - Your first feature flag

### Features

- [Providers](features/providers.md) - MySQL, PostgreSQL, MS SQL, and InMemory providers
- [Caching](features/caching.md) - MemoryCache and Redis caching strategies
- [Dashboard UI](features/dashboard.md) - Web UI for managing flags and users
- [User Management](features/user-management.md) - Built-in authentication and user management
- [Programmatic API](features/programmatic-api.md) - Manage flags without UI
- [Aspect-Oriented Programming](features/aspect-oriented.md) - Declarative feature flags with attributes
- [Flag Values](features/flag-values.md) - Store and retrieve typed values
- [Auto-Migration](features/auto-migration.md) - Automatic database schema management

### Examples

- [Basic Examples](examples/basic-examples.md) - Simple feature flag scenarios
- [Advanced Examples](examples/advanced-examples.md) - Complex use cases
- [Aspect-Oriented Examples](examples/aspect-oriented-examples.md) - AOP usage examples
- [Real World Scenarios](examples/real-world-scenarios.md) - Production-ready examples

### API Reference

- [IFeatureFlagService](api-reference/feature-flag-service.md) - Core service interface
- [IFeatureFlagProvider](api-reference/feature-flag-provider.md) - Provider interface
- [Extension Methods](api-reference/extensions.md) - Helper extension methods
- [Models](api-reference/models.md) - Feature flag and user models

### Advanced Topics

- [Best Practices](advanced-topics/best-practices.md) - Production best practices
- [Performance](advanced-topics/performance.md) - Optimization and tuning
- [Testing](advanced-topics/testing.md) - Testing feature flags
- [Integration](advanced-topics/integration.md) - Integrate with existing systems
- [Custom Providers](advanced-topics/custom-providers.md) - Build your own provider

### Guides

- [Migration Guide](guides/migration.md) - Migrate from other feature flag libraries
- [Deployment Guide](guides/deployment.md) - Deploy Flaggy to production
- [Security Guide](guides/security.md) - Security best practices

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 📞 Contact

- GitHub: [MuratDincc](https://github.com/MuratDincc)
- LinkedIn: [Murat Dinç](https://www.linkedin.com/in/muratdincc)
- Medium: [Murat Dinç](https://medium.com/@muratdincc)

## 🌟 Next Steps

- [Getting Started →](getting-started/introduction.md)
- [View Examples →](examples/basic-examples.md)
- [API Reference →](api-reference/feature-flag-service.md)
- [Best Practices →](advanced-topics/best-practices.md)

---

<p align="center">
  Made with ❤️ for the .NET community
</p>
