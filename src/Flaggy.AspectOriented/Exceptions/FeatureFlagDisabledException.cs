namespace Flaggy.AspectOriented.Exceptions;

/// <summary>
/// Exception thrown when a method is called but the required feature flag is disabled
/// </summary>
public class FeatureFlagDisabledException : InvalidOperationException
{
    /// <summary>
    /// The feature flag key that was checked
    /// </summary>
    public string FlagKey { get; }

    /// <summary>
    /// Initializes a new instance of the FeatureFlagDisabledException class
    /// </summary>
    /// <param name="flagKey">The feature flag key that is disabled</param>
    public FeatureFlagDisabledException(string flagKey)
        : base($"Feature flag '{flagKey}' is disabled. The method cannot be executed.")
    {
        FlagKey = flagKey;
    }

    /// <summary>
    /// Initializes a new instance of the FeatureFlagDisabledException class with a custom message
    /// </summary>
    /// <param name="flagKey">The feature flag key that is disabled</param>
    /// <param name="message">Custom exception message</param>
    public FeatureFlagDisabledException(string flagKey, string message)
        : base(message)
    {
        FlagKey = flagKey;
    }
}

