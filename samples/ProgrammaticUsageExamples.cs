using Flaggy.Abstractions;
using Flaggy.Extensions;
using Flaggy.Helpers;
using Flaggy.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Flaggy.Samples;

/// <summary>
/// Examples of programmatic feature flag management without UI
/// </summary>
public class ProgrammaticUsageExamples
{
    // ============================================================
    // EXAMPLE 1: Basic CRUD Operations
    // ============================================================
    public static async Task Example1_BasicCrudOperations(IFeatureFlagService flagService)
    {
        // Create a new flag
        await flagService.CreateFlagAsync(new FeatureFlag
        {
            Key = "new-checkout-flow",
            IsEnabled = false,
            Description = "Enable new checkout flow"
        });

        // List all flags
        var allFlags = await flagService.GetAllFlagsAsync();
        foreach (var flag in allFlags)
        {
            Console.WriteLine($"{flag.Key}: {(flag.IsEnabled ? "Enabled" : "Disabled")}");
        }

        // Get a specific flag
        var flag = await flagService.GetFlagAsync("new-checkout-flow");
        if (flag != null)
        {
            Console.WriteLine($"Flag found: {flag.Key}");
        }

        // Update the flag
        flag!.IsEnabled = true;
        await flagService.UpdateFlagAsync(flag);

        // Delete the flag
        await flagService.DeleteFlagAsync("new-checkout-flow");
    }

    // ============================================================
    // EXAMPLE 2: Using Extension Methods
    // ============================================================
    public static async Task Example2_ExtensionMethods(IFeatureFlagService flagService)
    {
        // Create only if doesn't exist
        await flagService.CreateFlagIfNotExistsAsync(
            "dark-mode",
            isEnabled: true,
            description: "Enable dark mode");

        // Upsert (create or update)
        await flagService.UpsertFlagAsync(
            "beta-features",
            isEnabled: false,
            description: "Beta features for testing");

        // Enable/Disable flags
        await flagService.EnableFlagAsync("dark-mode");
        await flagService.DisableFlagAsync("beta-features");

        // Toggle flag
        await flagService.ToggleFlagAsync("dark-mode");

        // Update only value
        await flagService.UpdateFlagValueAsync("dark-mode", "auto");

        // Update only description
        await flagService.UpdateFlagDescriptionAsync(
            "dark-mode",
            "Enable dark mode with auto-detection");

        // Check if flag exists
        bool exists = await flagService.FlagExistsAsync("dark-mode");
        Console.WriteLine($"dark-mode exists: {exists}");

        // Get enabled flags only
        var enabledFlags = await flagService.GetEnabledFlagsAsync();
        Console.WriteLine($"Enabled flags: {enabledFlags.Count()}");

        // Get disabled flags only
        var disabledFlags = await flagService.GetDisabledFlagsAsync();
        Console.WriteLine($"Disabled flags: {disabledFlags.Count()}");

        // Get summary
        var summary = await flagService.GetFlagsSummaryAsync();
        Console.WriteLine($"Total: {summary.TotalCount}, Enabled: {summary.EnabledCount}, Disabled: {summary.DisabledCount}");

        // Delete multiple flags
        await flagService.DeleteFlagsAsync(new[] { "dark-mode", "beta-features" });

        // Delete all disabled flags
        await flagService.DeleteAllDisabledFlagsAsync();
    }

    // ============================================================
    // EXAMPLE 3: Using Fluent Builder
    // ============================================================
    public static async Task Example3_FluentBuilder(IFeatureFlagService flagService)
    {
        var initializer = new FeatureFlagInitializer(flagService);

        // Create flag with fluent API
        await initializer.CreateFlag("premium-features")
            .Enabled()
            .WithDescription("Premium features for paid users")
            .WithValue("tier-1,tier-2,tier-3")
            .CreateIfNotExistsAsync();

        // Create multiple flags
        await initializer.CreateFlag("maintenance-mode")
            .Disabled()
            .WithDescription("Enable maintenance mode")
            .UpsertAsync();

        await initializer.CreateFlag("analytics")
            .Enabled()
            .WithValue("google-analytics")
            .WithDescription("Analytics integration")
            .CreateAsync();
    }

    // ============================================================
    // EXAMPLE 4: Seeding Flags at Startup
    // ============================================================
    public static async Task Example4_SeedingFlags(IFeatureFlagService flagService)
    {
        // Seed multiple flags (only creates if they don't exist)
        await flagService.SeedFlagsAsync(new[]
        {
            new FeatureFlag
            {
                Key = "feature-a",
                IsEnabled = true,
                Description = "Feature A"
            },
            new FeatureFlag
            {
                Key = "feature-b",
                IsEnabled = false,
                Description = "Feature B"
            },
            new FeatureFlag
            {
                Key = "feature-c",
                IsEnabled = true,
                Value = "experimental",
                Description = "Feature C with value"
            }
        });
    }

    // ============================================================
    // EXAMPLE 5: Startup Configuration in Program.cs
    // ============================================================
    public static void Example5_StartupConfiguration()
    {
        var builder = WebApplication.CreateBuilder();

        // Configure Flaggy with PostgreSQL
        builder.Services.AddFlaggyPostgreSql("Host=localhost;Database=mydb;Username=user;Password=pass");

        var app = builder.Build();

        // Initialize flags at startup
        await app.InitializeFeatureFlagsAsync(async flagService =>
        {
            // Seed default flags
            await flagService.SeedFlagsAsync(new[]
            {
                new FeatureFlag
                {
                    Key = "welcome-banner",
                    IsEnabled = true,
                    Description = "Show welcome banner"
                },
                new FeatureFlag
                {
                    Key = "new-dashboard",
                    IsEnabled = false,
                    Description = "New dashboard design"
                }
            });

            // Or use fluent API
            var initializer = new FeatureFlagInitializer(flagService);
            await initializer.CreateFlag("notifications")
                .Enabled()
                .WithDescription("Email notifications")
                .CreateIfNotExistsAsync();
        });

        app.Run();
    }

    // ============================================================
    // EXAMPLE 6: Using Flags in Controllers/Services
    // ============================================================
    public class MyService
    {
        private readonly IFeatureFlagService _flagService;

        public MyService(IFeatureFlagService flagService)
        {
            _flagService = flagService;
        }

        public async Task<string> GetDashboardHtml()
        {
            // Check if new dashboard is enabled
            if (await _flagService.IsFlagEnabledAsync("new-dashboard"))
            {
                return GetNewDashboard();
            }
            return GetOldDashboard();
        }

        public async Task ProcessPayment()
        {
            // Check feature with value
            var paymentGateway = await _flagService.GetFlagValueAsync("payment-gateway");
            if (paymentGateway == "stripe")
            {
                ProcessStripePayment();
            }
            else
            {
                ProcessDefaultPayment();
            }
        }

        // Helper methods
        private string GetNewDashboard() => "<html>New Dashboard</html>";
        private string GetOldDashboard() => "<html>Old Dashboard</html>";
        private void ProcessStripePayment() { }
        private void ProcessDefaultPayment() { }
    }

    // ============================================================
    // EXAMPLE 7: Managing Flags from Admin Panel/API
    // ============================================================
    public class FlagManagementController
    {
        private readonly IFeatureFlagService _flagService;

        public FlagManagementController(IFeatureFlagService flagService)
        {
            _flagService = flagService;
        }

        // Get all flags
        public async Task<IEnumerable<FeatureFlag>> GetAll()
        {
            return await _flagService.GetAllFlagsAsync();
        }

        // Create new flag
        public async Task<bool> Create(string key, bool isEnabled, string? description)
        {
            return await _flagService.CreateFlagIfNotExistsAsync(key, isEnabled, description: description);
        }

        // Toggle flag
        public async Task<bool> Toggle(string key)
        {
            return await _flagService.ToggleFlagAsync(key);
        }

        // Delete flag
        public async Task<bool> Delete(string key)
        {
            return await _flagService.DeleteFlagAsync(key);
        }

        // Bulk operations
        public async Task EnableAll(string[] keys)
        {
            foreach (var key in keys)
            {
                await _flagService.EnableFlagAsync(key);
            }
        }

        public async Task DisableAll(string[] keys)
        {
            foreach (var key in keys)
            {
                await _flagService.DisableFlagAsync(key);
            }
        }
    }

    // ============================================================
    // EXAMPLE 8: Console Application
    // ============================================================
    public static async Task Example8_ConsoleApp()
    {
        var services = new ServiceCollection();

        // Add Flaggy with in-memory provider
        services.AddFlaggy(options =>
        {
            options.Provider = new Flaggy.Providers.InMemoryFeatureFlagProvider();
        });

        var serviceProvider = services.BuildServiceProvider();
        var flagService = serviceProvider.GetRequiredService<IFeatureFlagService>();

        // Create some flags
        await flagService.CreateFlagAsync(new FeatureFlag
        {
            Key = "feature-1",
            IsEnabled = true,
            Description = "First feature"
        });

        await flagService.CreateFlagAsync(new FeatureFlag
        {
            Key = "feature-2",
            IsEnabled = false,
            Description = "Second feature"
        });

        // List all flags
        Console.WriteLine("All feature flags:");
        var flags = await flagService.GetAllFlagsAsync();
        foreach (var flag in flags)
        {
            Console.WriteLine($"  {flag.Key}: {(flag.IsEnabled ? "✓" : "✗")} - {flag.Description}");
        }

        // Check specific flag
        if (await flagService.IsFlagEnabledAsync("feature-1"))
        {
            Console.WriteLine("\nFeature 1 is enabled!");
        }
    }
}
