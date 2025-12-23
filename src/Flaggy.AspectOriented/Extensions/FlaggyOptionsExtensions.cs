using Flaggy.Extensions;

namespace Flaggy.AspectOriented.Extensions;

/// <summary>
/// Extension methods for FlaggyOptions to enable aspect-oriented programming support
/// </summary>
public static class FlaggyOptionsExtensions
{
    /// <summary>
    /// Enables aspect-oriented programming support using Castle DynamicProxy.
    /// Methods decorated with [IsEnabled] attribute will automatically check feature flags before execution.
    /// </summary>
    /// <param name="options">The FlaggyOptions instance</param>
    /// <returns>The FlaggyOptions instance for method chaining</returns>
    public static FlaggyOptions UseAspectOriented(this FlaggyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.EnableAspectOriented = true;
        return options;
    }
}

