using Flaggy.Abstractions;
using Flaggy.Models;

namespace Flaggy.Extensions;

/// <summary>
/// Extension methods for IFeatureFlagService to simplify programmatic flag management
/// </summary>
public static class FeatureFlagServiceExtensions
{
    /// <summary>
    /// Creates a flag only if it doesn't already exist
    /// </summary>
    public static async Task<bool> CreateFlagIfNotExistsAsync(
        this IFeatureFlagService service,
        string key,
        bool isEnabled = false,
        string? value = null,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await service.GetFlagAsync(key, cancellationToken);
        if (existing != null)
            return false;

        return await service.CreateFlagAsync(new FeatureFlag
        {
            Key = key,
            IsEnabled = isEnabled,
            Value = value,
            Description = description
        }, cancellationToken);
    }

    /// <summary>
    /// Creates or updates a flag
    /// </summary>
    public static async Task<bool> UpsertFlagAsync(
        this IFeatureFlagService service,
        string key,
        bool isEnabled,
        string? value = null,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await service.GetFlagAsync(key, cancellationToken);

        var flag = new FeatureFlag
        {
            Key = key,
            IsEnabled = isEnabled,
            Value = value,
            Description = description
        };

        if (existing != null)
        {
            return await service.UpdateFlagAsync(flag, cancellationToken);
        }
        else
        {
            return await service.CreateFlagAsync(flag, cancellationToken);
        }
    }

    /// <summary>
    /// Enables a flag (sets IsEnabled to true)
    /// </summary>
    public static async Task<bool> EnableFlagAsync(
        this IFeatureFlagService service,
        string key,
        CancellationToken cancellationToken = default)
    {
        var flag = await service.GetFlagAsync(key, cancellationToken);
        if (flag == null)
            return false;

        flag.IsEnabled = true;
        return await service.UpdateFlagAsync(flag, cancellationToken);
    }

    /// <summary>
    /// Disables a flag (sets IsEnabled to false)
    /// </summary>
    public static async Task<bool> DisableFlagAsync(
        this IFeatureFlagService service,
        string key,
        CancellationToken cancellationToken = default)
    {
        var flag = await service.GetFlagAsync(key, cancellationToken);
        if (flag == null)
            return false;

        flag.IsEnabled = false;
        return await service.UpdateFlagAsync(flag, cancellationToken);
    }

    /// <summary>
    /// Toggles a flag's enabled state
    /// </summary>
    public static async Task<bool> ToggleFlagAsync(
        this IFeatureFlagService service,
        string key,
        CancellationToken cancellationToken = default)
    {
        var flag = await service.GetFlagAsync(key, cancellationToken);
        if (flag == null)
            return false;

        flag.IsEnabled = !flag.IsEnabled;
        return await service.UpdateFlagAsync(flag, cancellationToken);
    }

    /// <summary>
    /// Updates only the value of a flag
    /// </summary>
    public static async Task<bool> UpdateFlagValueAsync(
        this IFeatureFlagService service,
        string key,
        string? value,
        CancellationToken cancellationToken = default)
    {
        var flag = await service.GetFlagAsync(key, cancellationToken);
        if (flag == null)
            return false;

        flag.Value = value;
        return await service.UpdateFlagAsync(flag, cancellationToken);
    }

    /// <summary>
    /// Updates only the description of a flag
    /// </summary>
    public static async Task<bool> UpdateFlagDescriptionAsync(
        this IFeatureFlagService service,
        string key,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var flag = await service.GetFlagAsync(key, cancellationToken);
        if (flag == null)
            return false;

        flag.Description = description;
        return await service.UpdateFlagAsync(flag, cancellationToken);
    }

    /// <summary>
    /// Checks if a flag exists
    /// </summary>
    public static async Task<bool> FlagExistsAsync(
        this IFeatureFlagService service,
        string key,
        CancellationToken cancellationToken = default)
    {
        var flag = await service.GetFlagAsync(key, cancellationToken);
        return flag != null;
    }

    /// <summary>
    /// Gets all enabled flags
    /// </summary>
    public static async Task<IEnumerable<FeatureFlag>> GetEnabledFlagsAsync(
        this IFeatureFlagService service,
        CancellationToken cancellationToken = default)
    {
        var allFlags = await service.GetAllFlagsAsync(cancellationToken);
        return allFlags.Where(f => f.IsEnabled);
    }

    /// <summary>
    /// Gets all disabled flags
    /// </summary>
    public static async Task<IEnumerable<FeatureFlag>> GetDisabledFlagsAsync(
        this IFeatureFlagService service,
        CancellationToken cancellationToken = default)
    {
        var allFlags = await service.GetAllFlagsAsync(cancellationToken);
        return allFlags.Where(f => !f.IsEnabled);
    }

    /// <summary>
    /// Deletes multiple flags by keys
    /// </summary>
    public static async Task<int> DeleteFlagsAsync(
        this IFeatureFlagService service,
        IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        int deletedCount = 0;
        foreach (var key in keys)
        {
            if (await service.DeleteFlagAsync(key, cancellationToken))
            {
                deletedCount++;
            }
        }
        return deletedCount;
    }

    /// <summary>
    /// Deletes all disabled flags
    /// </summary>
    public static async Task<int> DeleteAllDisabledFlagsAsync(
        this IFeatureFlagService service,
        CancellationToken cancellationToken = default)
    {
        var disabledFlags = await service.GetDisabledFlagsAsync(cancellationToken);
        return await service.DeleteFlagsAsync(disabledFlags.Select(f => f.Key), cancellationToken);
    }

    /// <summary>
    /// Seeds initial flags (only creates if they don't exist)
    /// </summary>
    public static async Task SeedFlagsAsync(
        this IFeatureFlagService service,
        IEnumerable<FeatureFlag> flags,
        CancellationToken cancellationToken = default)
    {
        foreach (var flag in flags)
        {
            await service.CreateFlagIfNotExistsAsync(
                flag.Key,
                flag.IsEnabled,
                flag.Value,
                flag.Description,
                cancellationToken);
        }
    }

    /// <summary>
    /// Gets a summary of all flags (count, enabled count, disabled count)
    /// </summary>
    public static async Task<FlagsSummary> GetFlagsSummaryAsync(
        this IFeatureFlagService service,
        CancellationToken cancellationToken = default)
    {
        var allFlags = await service.GetAllFlagsAsync(cancellationToken);
        var flagsList = allFlags.ToList();

        return new FlagsSummary
        {
            TotalCount = flagsList.Count,
            EnabledCount = flagsList.Count(f => f.IsEnabled),
            DisabledCount = flagsList.Count(f => !f.IsEnabled)
        };
    }
}

/// <summary>
/// Summary information about feature flags
/// </summary>
public class FlagsSummary
{
    public int TotalCount { get; set; }
    public int EnabledCount { get; set; }
    public int DisabledCount { get; set; }
}
