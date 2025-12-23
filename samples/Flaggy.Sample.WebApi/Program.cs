using Flaggy.Abstractions;
using Flaggy.Extensions;
using Flaggy.Helpers;
using Flaggy.UI.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// ===========================================
// Flaggy Configuration Examples
// ===========================================

// Example 1: InMemory Provider (Development - with JSON persistence)
// builder.Services.AddFlaggy(options =>
// {
//     options.UseInMemory();
//     options.UseMemoryCache(TimeSpan.FromMinutes(5));
// });

// Example 2: InMemory with Redis Cache
// builder.Services.AddFlaggy(options =>
// {
//     options.UseInMemory();
//     options.UseRedisCache("localhost:6379", TimeSpan.FromMinutes(10));
// });

// Example 3: PostgreSQL with Memory Cache (Recommended for Production)
var connectionString = builder.Configuration.GetConnectionString("PostgreSQL")
    ?? "Host=localhost;Database=flaggy_sample;Username=postgres;Password=postgres";

builder.Services.AddFlaggy(options =>
{
    options.UseRedisCache("localhost:6379,user=username,password=password", TimeSpan.FromMinutes(10));
    
    options.UsePostgreSQL(
        connectionString: connectionString,
        tableName: "feature_flags",
        userTableName: "users",
        autoMigrate: true);
});

// Example 4: PostgreSQL with Redis Cache (High Performance)
// builder.Services.AddFlaggy(options =>
// {
//     options.UsePostgreSQL(connectionString, autoMigrate: true);
//     options.UseRedisCache("localhost:6379", TimeSpan.FromMinutes(10));
// });

// Example 5: MySQL Provider
// var connectionString = builder.Configuration.GetConnectionString("MySQL")
//     ?? "Server=localhost;Database=flaggy_sample;User=root;Password=password;";
// builder.Services.AddFlaggy(options =>
// {
//     options.UseMySQL(connectionString, autoMigrate: true);
//     options.UseMemoryCache(TimeSpan.FromMinutes(5));
// });

// Example 6: Microsoft SQL Server Provider
// var connectionString = builder.Configuration.GetConnectionString("MsSql")
//     ?? "Server=localhost;Database=flaggy_sample;User Id=sa;Password=YourPassword123;TrustServerCertificate=True";
// builder.Services.AddFlaggy(options =>
// {
//     options.UseMsSql(connectionString, autoMigrate: true);
//     options.UseMemoryCache(TimeSpan.FromMinutes(5));
// });

// Example 7: MongoDB Provider
// var mongoConnectionString = builder.Configuration.GetConnectionString("MongoDB")
//     ?? "mongodb://localhost:27017";
// var mongoDatabaseName = "flaggy_sample";
// builder.Services.AddFlaggy(options =>
// {
//     options.UseMongoDb(
//         connectionString: mongoConnectionString,
//         databaseName: mongoDatabaseName,
//         collectionName: "feature_flags",
//         userCollectionName: "users",
//         autoMigrate: true);
//     options.UseMemoryCache(TimeSpan.FromMinutes(5));
// });

var app = builder.Build();

// Seed initial feature flags
await app.InitializeFeatureFlagsAsync(async flagService =>
{
    var initializer = new FeatureFlagInitializer(flagService);

    // Seed default flags
    await initializer.CreateFlag("extended-forecast")
        .Enabled()
        .WithDescription("Show 10-day weather forecast instead of 5-day")
        .CreateIfNotExistsAsync();

    await initializer.CreateFlag("max-users")
        .Enabled()
        .WithValue("1000")
        .WithDescription("Maximum number of users allowed")
        .CreateIfNotExistsAsync();

    await initializer.CreateFlag("discount-rate")
        .Enabled()
        .WithValue("0.15")
        .WithDescription("Current discount rate (15%)")
        .CreateIfNotExistsAsync();

    await initializer.CreateFlag("welcome-message")
        .Enabled()
        .WithValue("Welcome to Flaggy Sample API!")
        .WithDescription("Welcome message shown to users")
        .CreateIfNotExistsAsync();

    await initializer.CreateFlag("maintenance-mode")
        .Disabled()
        .WithDescription("Enable maintenance mode to block all requests")
        .CreateIfNotExistsAsync();

    await initializer.CreateFlag("new-checkout-flow")
        .Disabled()
        .WithDescription("Enable new checkout flow (gradually rolling out)")
        .CreateIfNotExistsAsync();
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Add Flaggy UI Dashboard
app.UseFlaggyUI();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", async (IFeatureFlagService flagService) =>
{
    var isExtendedForecastEnabled = await flagService.IsEnabledAsync("extended-forecast");
    var count = isExtendedForecastEnabled ? 10 : 5;

    var forecast = Enumerable.Range(1, count).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

// Example: Using flag with integer value and default value
app.MapGet("/users/max-limit", async (IFeatureFlagService flagService) =>
{
    // If flag doesn't exist or is disabled, returns 100 as default
    var maxUsers = await flagService.GetValueAsync<int>("max-users", defaultValue: 100);
    return Results.Ok(new { maxUsers, message = "Default is 100 if flag is disabled or not set" });
})
.WithName("GetMaxUsers");

// Example: Using flag with decimal value for discount
app.MapGet("/products/discount", async (IFeatureFlagService flagService) =>
{
    // If flag doesn't exist or is disabled, returns 0.0 as default (no discount)
    var discountRate = await flagService.GetValueAsync<double>("discount-rate", defaultValue: 0.0);
    var originalPrice = 100.0;
    var finalPrice = originalPrice * (1 - discountRate ?? 0);
    return Results.Ok(new { originalPrice, discountRate, finalPrice });
})
.WithName("GetDiscount");

// Example: Using flag with string value and default value
app.MapGet("/welcome", async (IFeatureFlagService flagService) =>
{
    // If flag doesn't exist or is disabled, returns "Welcome!" as default
    var welcomeMessage = await flagService.GetValueAsync("welcome-message", defaultValue: "Welcome!");
    return Results.Ok(new { message = welcomeMessage });
})
.WithName("GetWelcomeMessage");

// Cache Management Examples
// ===========================

// Example: Manual cache refresh
app.MapPost("/api/cache/refresh", async (IFeatureFlagService flagService) =>
{
    await flagService.RefreshCacheAsync();
    return Results.Ok(new { message = "Cache refreshed successfully", timestamp = DateTime.UtcNow });
})
.WithName("RefreshCache")
.WithDescription("Manually refresh the feature flags cache");

// Example: Get all flags (demonstrates cache usage)
app.MapGet("/api/flags", async (IFeatureFlagService flagService) =>
{
    var startTime = DateTime.UtcNow;
    var flags = await flagService.GetAllFlagsAsync();
    var elapsed = (DateTime.UtcNow - startTime).TotalMilliseconds;

    return Results.Ok(new
    {
        flags,
        count = flags.Count(),
        elapsedMs = elapsed,
        note = "First call fetches from provider and caches. Subsequent calls use cache until expiration."
    });
})
.WithName("GetAllFlags")
.WithDescription("Get all feature flags with cache performance info");

// Example: Get specific flag details
app.MapGet("/api/flags/{key}", async (string key, IFeatureFlagService flagService) =>
{
    var flag = await flagService.GetFlagAsync(key);
    if (flag == null)
    {
        return Results.NotFound(new { message = $"Flag '{key}' not found" });
    }
    return Results.Ok(flag);
})
.WithName("GetFlag")
.WithDescription("Get a specific feature flag by key");

app.MapGet("/", () => Results.Redirect("/flaggy"));

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
