using Castle.DynamicProxy;
using Flaggy.Abstractions;
using Flaggy.AspectOriented.Attributes;
using Flaggy.AspectOriented.Exceptions;
using System.Reflection;
using Microsoft.Extensions.Logging;

namespace Flaggy.AspectOriented.Interceptors;

/// <summary>
/// Interceptor that checks feature flags before method execution
/// </summary>
public class IsEnabledInterceptor : IInterceptor
{
    private readonly IFeatureFlagService _featureFlagService;
    private readonly Microsoft.Extensions.Logging.ILogger<IsEnabledInterceptor>? _logger;

    /// <summary>
    /// Initializes a new instance of the IsEnabledInterceptor class
    /// </summary>
    /// <param name="featureFlagService">The feature flag service to check flags</param>
    /// <param name="logger">Optional logger for debugging</param>
    public IsEnabledInterceptor(
        IFeatureFlagService featureFlagService,
        Microsoft.Extensions.Logging.ILogger<IsEnabledInterceptor>? logger = null)
    {
        _featureFlagService = featureFlagService ?? throw new ArgumentNullException(nameof(featureFlagService));
        _logger = logger;
    }

    /// <summary>
    /// Intercepts method invocations and checks feature flags
    /// </summary>
    public void Intercept(IInvocation invocation)
    {
        var method = invocation.Method;

        // When using Castle DynamicProxy with interfaces, invocation.Method refers to the interface method
        // but the attribute is on the implementation class. We need to check the implementation.

        // First, try to find attribute on the interface method (in case it's defined there)
        // When using Castle DynamicProxy with interfaces, we need to get the method from the declaring type
        IsEnabledAttribute? attribute = null;

        if (method.DeclaringType?.IsInterface == true)
        {
            // Get the method from the interface type directly
            var parameterTypes = method.GetParameters().Select(p => p.ParameterType).ToArray();
            var interfaceMethod = method.DeclaringType.GetMethod(
                method.Name,
                BindingFlags.Public | BindingFlags.Instance,
                null,
                parameterTypes,
                null);

            if (interfaceMethod != null)
            {
                // Try GetCustomAttribute first
                attribute = interfaceMethod.GetCustomAttribute<IsEnabledAttribute>(inherit: false);

                // If not found, try GetCustomAttributes
                if (attribute == null)
                {
                    var attributes = interfaceMethod.GetCustomAttributes(typeof(IsEnabledAttribute), false);
                    attribute = attributes.FirstOrDefault() as IsEnabledAttribute;
                }

                // If still not found, try GetCustomAttributesData for interface methods
                if (attribute == null)
                {
                    var attributesData = interfaceMethod.GetCustomAttributesData();
                    foreach (var attrData in attributesData)
                    {
                        if (attrData.AttributeType == typeof(IsEnabledAttribute) ||
                            attrData.AttributeType.Name == nameof(IsEnabledAttribute))
                        {
                            // Reconstruct the attribute from attribute data
                            var flagKey = attrData.ConstructorArguments[0].Value?.ToString();
                            if (!string.IsNullOrEmpty(flagKey))
                            {
                                attribute = new IsEnabledAttribute(flagKey);
                                // Set properties if they exist
                                foreach (var namedArg in attrData.NamedArguments)
                                {
                                    if (namedArg is { MemberName: "Behavior", TypedValue.Value: FeatureFlagDisabledBehavior behavior })
                                    {
                                        attribute.Behavior = behavior;
                                    }
                                    else if (namedArg is { MemberName: "ExceptionMessage", TypedValue.Value: string exceptionMessage })
                                    {
                                        attribute.ExceptionMessage = exceptionMessage;
                                    }
                                    else if (namedArg is { MemberName: "CustomDefaultValue", TypedValue.Value: string customDefaultValue })
                                    {
                                        attribute.CustomDefaultValue = customDefaultValue;
                                    }
                                }
                            }
                            break;
                        }
                    }
                }
            }
        }

        // If not found on interface, try the method itself (for non-interface methods)
        if (attribute == null)
        {
            attribute = method.GetCustomAttribute<IsEnabledAttribute>(inherit: true);
        }

        // If not found on interface, check the implementation class
        // invocation.TargetType is the actual implementation class (e.g., WeatherService)
        if (attribute == null && invocation.TargetType != null)
        {
            // Find the corresponding method in the implementation class
            var parameterTypes = method.GetParameters().Select(p => p.ParameterType).ToArray();
            var implementationMethod = invocation.TargetType.GetMethod(
                method.Name,
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                parameterTypes,
                null);

            if (implementationMethod != null)
            {
                attribute = implementationMethod.GetCustomAttribute<IsEnabledAttribute>(inherit: true);
            }
        }

        // If no attribute, proceed with normal execution
        if (attribute == null)
        {
            invocation.Proceed();
            return;
        }

        // Check if feature flag is enabled
        // Using ConfigureAwait(false) to avoid potential deadlocks
        var isEnabled = _featureFlagService.IsEnabledAsync(attribute.FlagKey).ConfigureAwait(false).GetAwaiter().GetResult();

        if (isEnabled)
        {
            // Flag is enabled, proceed with normal execution
            invocation.Proceed();
            return;
        }

        // Flag is disabled, handle according to behavior
        HandleDisabledFlag(invocation, attribute);
    }

    private void HandleDisabledFlag(IInvocation invocation, IsEnabledAttribute attribute)
    {
        _logger?.LogWarning(
            "Feature flag '{FlagKey}' is disabled. Method '{MethodName}' execution blocked.",
            attribute.FlagKey,
            invocation.Method.Name);

        switch (attribute.Behavior)
        {
            case FeatureFlagDisabledBehavior.ThrowException:
                var message = attribute.ExceptionMessage
                    ?? $"Feature flag '{attribute.FlagKey}' is disabled. The method '{invocation.Method.Name}' cannot be executed.";
                throw new FeatureFlagDisabledException(attribute.FlagKey, message);

            case FeatureFlagDisabledBehavior.ReturnDefault:
                SetDefaultReturnValue(invocation);
                break;

            case FeatureFlagDisabledBehavior.ReturnCustomDefault:
                SetCustomDefaultReturnValue(invocation, attribute);
                break;
        }
    }

    private static void SetDefaultReturnValue(IInvocation invocation)
    {
        var returnType = invocation.Method.ReturnType;

        if (returnType == typeof(void) || returnType == typeof(Task))
        {
            // For void methods, just don't proceed
            return;
        }

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
        {
            // For Task<T>, return a completed task with default value
            var resultType = returnType.GetGenericArguments()[0];
            var defaultValue = GetDefaultValue(resultType);
            var taskType = typeof(Task<>).MakeGenericType(resultType);
            var fromResultMethod = taskType.GetMethod("FromResult", BindingFlags.Public | BindingFlags.Static, null,
                [resultType], null);
            if (fromResultMethod != null)
            {
                invocation.ReturnValue = fromResultMethod.Invoke(null, [defaultValue]);
            }
            else
            {
                // Fallback: create Task manually
                var taskCompletionSource = Activator.CreateInstance(typeof(TaskCompletionSource<>).MakeGenericType(resultType));
                var setResultMethod = taskCompletionSource!.GetType().GetMethod("SetResult");
                setResultMethod?.Invoke(taskCompletionSource, [defaultValue]);
                var taskProperty = taskCompletionSource.GetType().GetProperty("Task");
                invocation.ReturnValue = taskProperty?.GetValue(taskCompletionSource);
            }
            return;
        }

        // For synchronous methods, return default value
        invocation.ReturnValue = GetDefaultValue(returnType);
    }

    private void SetCustomDefaultReturnValue(IInvocation invocation, IsEnabledAttribute attribute)
    {
        if (string.IsNullOrWhiteSpace(attribute.CustomDefaultValue))
        {
            // Fallback to default if no custom value provided
            SetDefaultReturnValue(invocation);
            return;
        }

        var returnType = invocation.Method.ReturnType;

        if (returnType == typeof(void) || returnType == typeof(Task))
        {
            return;
        }

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
        {
            var resultType = returnType.GetGenericArguments()[0];
            var convertedValue = ConvertValue(attribute.CustomDefaultValue, resultType);
            var taskType = typeof(Task<>).MakeGenericType(resultType);
            var fromResultMethod = taskType.GetMethod("FromResult", BindingFlags.Public | BindingFlags.Static, null,
                [resultType], null);
            if (fromResultMethod != null)
            {
                invocation.ReturnValue = fromResultMethod.Invoke(null, [convertedValue]);
            }
            else
            {
                // Fallback: create Task manually
                var taskCompletionSource = Activator.CreateInstance(typeof(TaskCompletionSource<>).MakeGenericType(resultType));
                var setResultMethod = taskCompletionSource!.GetType().GetMethod("SetResult");
                setResultMethod?.Invoke(taskCompletionSource, [convertedValue]);
                var taskProperty = taskCompletionSource.GetType().GetProperty("Task");
                invocation.ReturnValue = taskProperty?.GetValue(taskCompletionSource);
            }
            return;
        }

        invocation.ReturnValue = ConvertValue(attribute.CustomDefaultValue, returnType);
    }

    private static object? GetDefaultValue(Type type)
    {
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }

    private object? ConvertValue(string value, Type targetType)
    {
        try
        {
            if (targetType == typeof(string))
            {
                return value;
            }

            if (targetType.IsEnum)
            {
                return Enum.Parse(targetType, value, true);
            }

            var converter = System.ComponentModel.TypeDescriptor.GetConverter(targetType);
            if (converter.CanConvertFrom(typeof(string)))
            {
                return converter.ConvertFromString(value);
            }

            // Try direct conversion
            return Convert.ChangeType(value, targetType);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex,
                "Failed to convert custom default value '{Value}' to type '{Type}'. Using default value instead.",
                value, targetType.Name);
            return GetDefaultValue(targetType);
        }
    }
}

