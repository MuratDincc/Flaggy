using Flaggy.Abstractions;
using Flaggy.Extensions;
using Flaggy.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Flaggy.Helpers;

/// <summary>
/// Helper class for initializing and seeding feature flags at startup
/// </summary>
public class FeatureFlagInitializer
{
    private readonly IFeatureFlagService _flagService;

    public FeatureFlagInitializer(IFeatureFlagService flagService)
    {
        _flagService = flagService ?? throw new ArgumentNullException(nameof(flagService));
    }

    /// <summary>
    /// Seeds default flags (only creates if they don't exist)
    /// </summary>
    public async Task SeedAsync(params FeatureFlag[] flags)
    {
        await _flagService.SeedFlagsAsync(flags);
    }

    /// <summary>
    /// Adds or updates multiple flags
    /// </summary>
    public async Task UpsertAsync(params FeatureFlag[] flags)
    {
        foreach (var flag in flags)
        {
            await _flagService.UpsertFlagAsync(
                flag.Key,
                flag.IsEnabled,
                flag.Value,
                flag.Description);
        }
    }

    /// <summary>
    /// Creates a new flag builder for fluent configuration
    /// </summary>
    public FlagBuilder CreateFlag(string key)
    {
        return new FlagBuilder(_flagService, key);
    }
}

/// <summary>
/// Fluent builder for creating feature flags
/// </summary>
public class FlagBuilder
{
    private readonly IFeatureFlagService _flagService;
    private readonly string _key;
    private bool _isEnabled;
    private string? _value;
    private string? _description;

    internal FlagBuilder(IFeatureFlagService flagService, string key)
    {
        _flagService = flagService;
        _key = key;
    }

    public FlagBuilder Enabled(bool isEnabled = true)
    {
        _isEnabled = isEnabled;
        return this;
    }

    public FlagBuilder Disabled()
    {
        _isEnabled = false;
        return this;
    }

    public FlagBuilder WithValue(string? value)
    {
        _value = value;
        return this;
    }

    public FlagBuilder WithDescription(string? description)
    {
        _description = description;
        return this;
    }

    public async Task<bool> CreateAsync(CancellationToken cancellationToken = default)
    {
        return await _flagService.CreateFlagAsync(new FeatureFlag
        {
            Key = _key,
            IsEnabled = _isEnabled,
            Value = _value,
            Description = _description
        }, cancellationToken);
    }

    public async Task<bool> CreateIfNotExistsAsync(CancellationToken cancellationToken = default)
    {
        return await _flagService.CreateFlagIfNotExistsAsync(
            _key,
            _isEnabled,
            _value,
            _description,
            cancellationToken);
    }

    public async Task<bool> UpsertAsync(CancellationToken cancellationToken = default)
    {
        return await _flagService.UpsertFlagAsync(
            _key,
            _isEnabled,
            _value,
            _description,
            cancellationToken);
    }
}

/// <summary>
/// Extension methods for IHost to initialize feature flags
/// </summary>
public static class FeatureFlagInitializerExtensions
{
    /// <summary>
    /// Initializes feature flags at application startup
    /// </summary>
    public static async Task<IHost> InitializeFeatureFlagsAsync(
        this IHost host,
        Func<IFeatureFlagService, Task> configureFlags)
    {
        using var scope = host.Services.CreateScope();
        var flagService = scope.ServiceProvider.GetRequiredService<IFeatureFlagService>();
        await configureFlags(flagService);
        return host;
    }

    /// <summary>
    /// Seeds feature flags at application startup (only creates if they don't exist)
    /// </summary>
    public static async Task<IHost> SeedFeatureFlagsAsync(
        this IHost host,
        params FeatureFlag[] flags)
    {
        using var scope = host.Services.CreateScope();
        var flagService = scope.ServiceProvider.GetRequiredService<IFeatureFlagService>();
        await flagService.SeedFlagsAsync(flags);
        return host;
    }
}
