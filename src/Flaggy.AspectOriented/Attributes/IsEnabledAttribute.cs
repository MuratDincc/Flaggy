namespace Flaggy.AspectOriented.Attributes;

/// <summary>
/// Specifies the behavior when a feature flag is disabled
/// </summary>
public enum FeatureFlagDisabledBehavior
{
    /// <summary>
    /// Throw an exception when the feature flag is disabled
    /// </summary>
    ThrowException,

    /// <summary>
    /// Return default value (null for reference types, default for value types)
    /// </summary>
    ReturnDefault,

    /// <summary>
    /// Return a specific default value if provided
    /// </summary>
    ReturnCustomDefault
}

/// <summary>
/// Attribute to mark methods that require a feature flag to be enabled before execution.
/// When applied to a method, the method will only execute if the specified feature flag is enabled.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public class IsEnabledAttribute : Attribute
{
    /// <summary>
    /// The feature flag key to check
    /// </summary>
    public string FlagKey { get; }

    /// <summary>
    /// The behavior when the feature flag is disabled
    /// </summary>
    public FeatureFlagDisabledBehavior Behavior { get; set; } = FeatureFlagDisabledBehavior.ThrowException;

    /// <summary>
    /// Custom exception message when Behavior is ThrowException
    /// </summary>
    public string? ExceptionMessage { get; set; }

    /// <summary>
    /// Custom default value when Behavior is ReturnCustomDefault (as string, will be converted to method return type)
    /// </summary>
    public string? CustomDefaultValue { get; set; }

    /// <summary>
    /// Initializes a new instance of the IsEnabledAttribute class
    /// </summary>
    /// <param name="flagKey">The feature flag key to check</param>
    public IsEnabledAttribute(string flagKey)
    {
        if (string.IsNullOrWhiteSpace(flagKey))
        {
            throw new ArgumentException("Flag key cannot be null or empty", nameof(flagKey));
        }

        FlagKey = flagKey;
    }
}

