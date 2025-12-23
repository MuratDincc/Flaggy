# Aspect-Oriented Programming Examples

This document provides practical examples of using Flaggy's aspect-oriented programming features.

## Table of Contents

- [Basic Example](#basic-example)
- [Exception Handling](#exception-handling)
- [Return Default Values](#return-default-values)
- [Custom Default Values](#custom-default-values)
- [Multiple Services](#multiple-services)
- [Real-World Scenario](#real-world-scenario)

## Basic Example

### Service Definition

```csharp
using Flaggy.AspectOriented.Attributes;

public interface IWeatherService
{
    Task<IEnumerable<WeatherForecast>> GetExtendedForecastAsync();
    Task<IEnumerable<WeatherForecast>> GetStandardForecastAsync();
}

public class WeatherService : IWeatherService
{
    [IsEnabled("extended-forecast")]
    public async Task<IEnumerable<WeatherForecast>> GetExtendedForecastAsync()
    {
        await Task.Delay(100); // Simulate async operation
        return Enumerable.Range(1, 10).Select(i => new WeatherForecast
        {
            Date = DateOnly.FromDateTime(DateTime.Now.AddDays(i)),
            TemperatureC = Random.Shared.Next(-20, 55)
        });
    }

    public async Task<IEnumerable<WeatherForecast>> GetStandardForecastAsync()
    {
        await Task.Delay(50);
        return Enumerable.Range(1, 5).Select(i => new WeatherForecast
        {
            Date = DateOnly.FromDateTime(DateTime.Now.AddDays(i)),
            TemperatureC = Random.Shared.Next(-20, 55)
        });
    }
}
```

### Configuration

```csharp
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(connectionString);
    options.UseAspectOriented();
});

builder.Services.AddScoped<IWeatherService, WeatherService>();
builder.Services.FinalizeAspectOrientedServices();
```

### Usage

```csharp
app.MapGet("/api/weather/extended", async (IWeatherService weatherService) =>
{
    try
    {
        var forecast = await weatherService.GetExtendedForecastAsync();
        return Results.Ok(new { count = forecast.Count(), forecast });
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

## Exception Handling

### Service with Exception Behavior

```csharp
public interface ICheckoutService
{
    Task<CheckoutResult> ProcessCheckoutAsync(Cart cart);
}

public class CheckoutService : ICheckoutService
{
    [IsEnabled("new-checkout-flow", 
        ExceptionMessage = "The new checkout flow is currently unavailable.")]
    public async Task<CheckoutResult> ProcessCheckoutAsync(Cart cart)
    {
        // New checkout implementation
        return await ProcessWithNewFlowAsync(cart);
    }
}
```

### API Endpoint with Error Handling

```csharp
app.MapPost("/api/checkout", async (ICheckoutService checkoutService, Cart cart) =>
{
    try
    {
        var result = await checkoutService.ProcessCheckoutAsync(cart);
        return Results.Ok(result);
    }
    catch (FeatureFlagDisabledException ex)
    {
        return Results.StatusCode(503, new
        {
            error = "Service Unavailable",
            message = ex.Message,
            flagKey = ex.FlagKey,
            retryAfter = 3600 // seconds
        });
    }
});
```

## Return Default Values

### Service with ReturnDefault Behavior

```csharp
public interface IAnalyticsService
{
    Task<AnalyticsData?> GetPremiumAnalyticsAsync();
    Task<int> GetMaxUsersAsync();
}

public class AnalyticsService : IAnalyticsService
{
    [IsEnabled("premium-analytics", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
    public async Task<AnalyticsData?> GetPremiumAnalyticsAsync()
    {
        // Returns null if flag is disabled
        return await FetchPremiumAnalyticsAsync();
    }

    [IsEnabled("max-users", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
    public async Task<int> GetMaxUsersAsync()
    {
        // Returns 0 (default for int) if flag is disabled
        return await GetMaxUsersFromDatabaseAsync();
    }
}
```

### API Endpoint with Fallback

```csharp
app.MapGet("/api/analytics/premium", async (IAnalyticsService analyticsService) =>
{
    var data = await analyticsService.GetPremiumAnalyticsAsync();
    
    if (data == null)
    {
        // Feature is disabled, return basic analytics
        return Results.Ok(new
        {
            message = "Premium analytics not available",
            data = await GetBasicAnalyticsAsync()
        });
    }

    return Results.Ok(data);
});
```

## Custom Default Values

### Service with Custom Default

```csharp
public interface IConfigurationService
{
    Task<int> GetMaxUsersAsync();
    Task<double> GetDiscountRateAsync();
    Task<string> GetWelcomeMessageAsync();
}

public class ConfigurationService : IConfigurationService
{
    [IsEnabled("max-users",
        Behavior = FeatureFlagDisabledBehavior.ReturnCustomDefault,
        CustomDefaultValue = "100")]
    public async Task<int> GetMaxUsersAsync()
    {
        // If disabled, returns 100 instead of 0
        return await GetMaxUsersFromFlagAsync();
    }

    [IsEnabled("discount-rate",
        Behavior = FeatureFlagDisabledBehavior.ReturnCustomDefault,
        CustomDefaultValue = "0.0")]
    public async Task<double> GetDiscountRateAsync()
    {
        // If disabled, returns 0.0
        return await GetDiscountRateFromFlagAsync();
    }

    [IsEnabled("welcome-message",
        Behavior = FeatureFlagDisabledBehavior.ReturnCustomDefault,
        CustomDefaultValue = "Welcome!")]
    public async Task<string> GetWelcomeMessageAsync()
    {
        // If disabled, returns "Welcome!"
        return await GetWelcomeMessageFromFlagAsync();
    }
}
```

### Usage

```csharp
app.MapGet("/api/config/max-users", async (IConfigurationService configService) =>
{
    var maxUsers = await configService.GetMaxUsersAsync();
    // Will be 100 if flag is disabled, or the actual value if enabled
    return Results.Ok(new { maxUsers });
});
```

## Multiple Services

### Multiple Services with Different Flags

```csharp
public interface IWeatherService
{
    [IsEnabled("extended-forecast")]
    Task<IEnumerable<WeatherForecast>> GetExtendedForecastAsync();
    
    Task<IEnumerable<WeatherForecast>> GetStandardForecastAsync();
}

public interface IProductService
{
    [IsEnabled("new-product-api")]
    Task<Product> GetProductAsync(int id);
    
    [IsEnabled("premium-features", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
    Task<PremiumFeatures?> GetPremiumFeaturesAsync();
}

public interface ICheckoutService
{
    [IsEnabled("new-checkout-flow")]
    Task<CheckoutResult> ProcessCheckoutAsync(Cart cart);
}
```

### Registration

```csharp
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(connectionString);
    options.UseAspectOriented();
});

// Register all services
builder.Services.AddScoped<IWeatherService, WeatherService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICheckoutService, CheckoutService>();

// Finalize after all registrations
builder.Services.FinalizeAspectOrientedServices();
```

## Real-World Scenario

### E-Commerce Application

Complete example of an e-commerce application using aspect-oriented feature flags:

```csharp
// Services
public interface IProductService
{
    [IsEnabled("new-product-search")]
    Task<SearchResults> SearchProductsAsync(string query);
    
    Task<Product> GetProductAsync(int id);
}

public interface ICheckoutService
{
    [IsEnabled("new-checkout-flow")]
    Task<CheckoutResult> ProcessCheckoutAsync(Cart cart);
    
    [IsEnabled("express-checkout", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
    Task<ExpressCheckoutResult?> ProcessExpressCheckoutAsync(Cart cart);
}

public interface IPaymentService
{
    [IsEnabled("new-payment-gateway")]
    Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request);
}

// Configuration
builder.Services.AddFlaggy(options =>
{
    options.UsePostgreSQL(connectionString);
    options.UseAspectOriented();
});

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICheckoutService, CheckoutService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();

builder.Services.FinalizeAspectOrientedServices();

// API Endpoints
app.MapGet("/api/products/search", async (IProductService productService, string query) =>
{
    try
    {
        var results = await productService.SearchProductsAsync(query);
        return Results.Ok(results);
    }
    catch (FeatureFlagDisabledException)
    {
        // Fallback to legacy search
        return Results.Ok(await LegacySearchAsync(query));
    }
});

app.MapPost("/api/checkout", async (ICheckoutService checkoutService, Cart cart) =>
{
    try
    {
        var result = await checkoutService.ProcessCheckoutAsync(cart);
        return Results.Ok(result);
    }
    catch (FeatureFlagDisabledException ex)
    {
        return Results.StatusCode(503, new
        {
            error = "Checkout service unavailable",
            message = ex.Message
        });
    }
});

app.MapPost("/api/checkout/express", async (ICheckoutService checkoutService, Cart cart) =>
{
    var result = await checkoutService.ProcessExpressCheckoutAsync(cart);
    
    if (result == null)
    {
        // Express checkout not available, redirect to standard checkout
        return Results.Redirect("/api/checkout");
    }
    
    return Results.Ok(result);
});
```

## Testing

### Unit Testing with Aspect-Oriented Services

```csharp
[Fact]
public async Task GetExtendedForecast_WhenFlagEnabled_ReturnsData()
{
    // Arrange
    var flagService = new Mock<IFeatureFlagService>();
    flagService.Setup(x => x.IsEnabledAsync("extended-forecast"))
               .ReturnsAsync(true);
    
    var service = new WeatherService();
    // ... setup with proxy
    
    // Act
    var result = await service.GetExtendedForecastAsync();
    
    // Assert
    Assert.NotNull(result);
    Assert.Equal(10, result.Count());
}

[Fact]
public async Task GetExtendedForecast_WhenFlagDisabled_ThrowsException()
{
    // Arrange
    var flagService = new Mock<IFeatureFlagService>();
    flagService.Setup(x => x.IsEnabledAsync("extended-forecast"))
               .ReturnsAsync(false);
    
    var service = new WeatherService();
    // ... setup with proxy
    
    // Act & Assert
    await Assert.ThrowsAsync<FeatureFlagDisabledException>(
        () => service.GetExtendedForecastAsync());
}
```

## Related Topics

- [Aspect-Oriented Programming](../features/aspect-oriented.md) - Complete guide
- [Basic Examples](basic-examples.md) - Simple feature flag examples
- [Real-World Scenarios](real-world-scenarios.md) - Production examples

