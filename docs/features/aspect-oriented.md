# Aspect-Oriented Programming

Flaggy provides aspect-oriented programming (AOP) support using Castle DynamicProxy, allowing you to automatically check feature flags before method execution using attributes. This eliminates the need for manual feature flag checks in your code.

## Overview

Aspect-oriented programming with Flaggy offers:

- **Declarative Feature Flags**: Use `[IsEnabled]` attribute to mark methods that require feature flags
- **Automatic Interception**: Methods are automatically wrapped with feature flag checks
- **Zero Boilerplate**: No need for manual `if (await flagService.IsEnabledAsync(...))` checks
- **Flexible Behavior**: Control what happens when a flag is disabled (throw exception, return default, etc.)
- **Type-Safe**: Works seamlessly with dependency injection and interfaces

## Installation

To use aspect-oriented programming, install the `Flaggy.AspectOriented` package:

```bash
dotnet add package Flaggy.AspectOriented
```

## Configuration

Enable aspect-oriented support in your `AddFlaggy` configuration:

```csharp
using Flaggy.Extensions;
using Flaggy.AspectOriented.Extensions;

builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(connectionString);
    options.UseAspectOriented(); // Enable aspect-oriented support
});

// Register your services
builder.Services.AddScoped<IWeatherService, WeatherService>();

// IMPORTANT: Call this after registering all services that use [IsEnabled] attributes
builder.Services.FinalizeAspectOrientedServices();
```

## Basic Usage

### Step 1: Define Your Service Interface

```csharp
public interface IWeatherService
{
    Task<IEnumerable<WeatherForecast>> GetExtendedForecastAsync();
    Task<IEnumerable<WeatherForecast>> GetStandardForecastAsync();
}
```

### Step 2: Implement Your Service with Attributes

```csharp
using Flaggy.AspectOriented.Attributes;

public class WeatherService : IWeatherService
{
    [IsEnabled("extended-forecast")]
    public async Task<IEnumerable<WeatherForecast>> GetExtendedForecastAsync()
    {
        // This method will only execute if "extended-forecast" flag is enabled
        return await FetchExtendedDataAsync();
    }

    public async Task<IEnumerable<WeatherForecast>> GetStandardForecastAsync()
    {
        // No attribute - always available
        return await FetchStandardDataAsync();
    }
}
```

### Step 3: Use Your Service

```csharp
app.MapGet("/api/weather/extended", async (IWeatherService weatherService) =>
{
    try
    {
        var forecast = await weatherService.GetExtendedForecastAsync();
        return Results.Ok(forecast);
    }
    catch (FeatureFlagDisabledException ex)
    {
        return Results.BadRequest(new { 
            error = "Feature disabled", 
            flagKey = ex.FlagKey 
        });
    }
});
```

## IsEnabled Attribute

The `[IsEnabled]` attribute marks methods that require a feature flag to be enabled.

### Basic Syntax

```csharp
[IsEnabled("feature-flag-key")]
public async Task<Result> MyMethodAsync()
{
    // Method implementation
}
```

### Parameters

- **flagKey** (required): The feature flag key to check
- **Behavior** (optional): What happens when the flag is disabled (default: `ThrowException`)
- **ExceptionMessage** (optional): Custom exception message when behavior is `ThrowException`
- **CustomDefaultValue** (optional): Custom default value when behavior is `ReturnCustomDefault`

## Behavior Options

### ThrowException (Default)

When the feature flag is disabled, throws a `FeatureFlagDisabledException`:

```csharp
[IsEnabled("new-feature")]
public async Task<Data> GetDataAsync()
{
    // If "new-feature" is disabled, FeatureFlagDisabledException is thrown
    return await FetchDataAsync();
}
```

**Usage:**
```csharp
try
{
    var data = await service.GetDataAsync();
}
catch (FeatureFlagDisabledException ex)
{
    // Handle disabled feature
    return Results.BadRequest(new { error = ex.Message });
}
```

### ReturnDefault

When the feature flag is disabled, returns the default value for the return type:

```csharp
[IsEnabled("premium-data", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
public async Task<PremiumData?> GetPremiumDataAsync()
{
    // If "premium-data" is disabled, returns null (default for reference types)
    return await FetchPremiumDataAsync();
}
```

**Usage:**
```csharp
var data = await service.GetPremiumDataAsync();
if (data == null)
{
    // Feature is disabled, use fallback
    return Results.Ok(new { message = "Premium feature not available" });
}
```

### ReturnCustomDefault

When the feature flag is disabled, returns a custom default value:

```csharp
[IsEnabled("max-users", 
    Behavior = FeatureFlagDisabledBehavior.ReturnCustomDefault,
    CustomDefaultValue = "100")]
public async Task<int> GetMaxUsersAsync()
{
    // If "max-users" is disabled, returns 100
    return await GetMaxUsersFromDatabaseAsync();
}
```

**Supported Types:**
- Primitive types (int, double, bool, etc.)
- Enums
- Strings
- Any type with a `TypeConverter`

## Exception Handling

### FeatureFlagDisabledException

When a feature flag is disabled and behavior is `ThrowException`, a `FeatureFlagDisabledException` is thrown:

```csharp
using Flaggy.AspectOriented.Exceptions;

try
{
    await service.GetDataAsync();
}
catch (FeatureFlagDisabledException ex)
{
    // ex.FlagKey - The feature flag key that was checked
    // ex.Message - The exception message
    Console.WriteLine($"Feature '{ex.FlagKey}' is disabled");
}
```

### Custom Exception Message

```csharp
[IsEnabled("new-feature", 
    ExceptionMessage = "The new feature is currently unavailable. Please try again later.")]
public async Task<Result> GetDataAsync()
{
    // Custom exception message will be used
}
```

## Advanced Scenarios

### Multiple Feature Flags

You can apply the attribute to multiple methods in the same service:

```csharp
public class ProductService : IProductService
{
    [IsEnabled("new-checkout")]
    public async Task<CheckoutResult> ProcessCheckoutAsync(Cart cart)
    {
        // Requires "new-checkout" flag
    }

    [IsEnabled("premium-features")]
    public async Task<PremiumFeatures> GetPremiumFeaturesAsync()
    {
        // Requires "premium-features" flag
    }

    public async Task<Product> GetProductAsync(int id)
    {
        // No flag required - always available
    }
}
```

### Async Methods

Aspect-oriented programming works seamlessly with async methods:

```csharp
[IsEnabled("async-feature")]
public async Task<Data> GetDataAsync()
{
    await Task.Delay(100);
    return new Data();
}
```

### Task<T> Return Types

The interceptor properly handles `Task<T>` return types:

```csharp
[IsEnabled("data-feature", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
public async Task<Data?> GetDataAsync()
{
    // If disabled, returns Task.FromResult<Data?>(null)
}
```

### Void Methods

For void methods, when flag is disabled with `ReturnDefault` behavior, the method simply doesn't execute:

```csharp
[IsEnabled("logging-feature", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
public void LogEvent(string message)
{
    // If disabled, method doesn't execute
}
```

## Best Practices

### 1. Use Interfaces

Always use interfaces for services that use aspect-oriented programming:

```csharp
// ✅ Good
public interface IWeatherService { }
public class WeatherService : IWeatherService { }

// ❌ Bad - Won't work with Castle DynamicProxy
public class WeatherService { }
```

### 2. Register Services Before Finalizing

Always call `FinalizeAspectOrientedServices()` after registering all your services:

```csharp
builder.Services.AddFlaggy(options => { options.UseAspectOriented(); });
builder.Services.AddScoped<IWeatherService, WeatherService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.FinalizeAspectOrientedServices(); // Call last
```

### 3. Handle Exceptions Appropriately

Always handle `FeatureFlagDisabledException` in your API endpoints:

```csharp
app.MapGet("/api/data", async (IService service) =>
{
    try
    {
        return Results.Ok(await service.GetDataAsync());
    }
    catch (FeatureFlagDisabledException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});
```

### 4. Use ReturnDefault for Optional Features

For features that can gracefully degrade, use `ReturnDefault`:

```csharp
[IsEnabled("premium-features", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
public async Task<PremiumData?> GetPremiumDataAsync()
{
    // Returns null if disabled, allowing graceful fallback
}
```

### 5. Keep Flag Keys Consistent

Use consistent naming for feature flag keys:

```csharp
// ✅ Good
[IsEnabled("new-checkout-flow")]
[IsEnabled("premium-features")]

// ❌ Bad
[IsEnabled("newCheckout")]
[IsEnabled("Premium_Features")]
```

## Limitations

### Interface-Based Services Only

Castle DynamicProxy works best with interfaces. Services without interfaces may not be properly intercepted.

### Method-Level Only

Attributes can only be applied to methods, not properties or fields.

### Reflection Overhead

There is a small reflection overhead when checking attributes, but this is minimal and cached.

## Troubleshooting

### Service Not Being Intercepted

**Problem:** Service methods are not being intercepted.

**Solution:**
1. Ensure you're using an interface for your service
2. Call `FinalizeAspectOrientedServices()` after registering all services
3. Verify the attribute is on the implementation class, not just the interface

### Attribute Not Found

**Problem:** `[IsEnabled]` attribute is not being found.

**Solution:**
1. Ensure the attribute is on the implementation class method
2. Check that the method signature matches between interface and implementation
3. Verify the attribute namespace is imported: `using Flaggy.AspectOriented.Attributes;`

### Constructor Not Found Error

**Problem:** `Constructor not found` error when using aspect-oriented features.

**Solution:**
1. Ensure `Flaggy.AspectOriented` package is installed
2. Verify `UseAspectOriented()` is called in `AddFlaggy` configuration
3. Check that all required dependencies are registered

## Examples

See the [Aspect-Oriented Examples](../examples/aspect-oriented-examples.md) for complete working examples.

## Related Topics

- [Programmatic API](programmatic-api.md) - Manual feature flag checks
- [Best Practices](../advanced-topics/best-practices.md) - Production best practices
- [Integration](../advanced-topics/integration.md) - Integration patterns

