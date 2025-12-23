namespace Flaggy.Sample.WebApi.Services;

/// <summary>
/// Weather service interface for demonstrating aspect-oriented feature flags
/// </summary>
public interface IWeatherService
{
    /// <summary>
    /// Gets extended weather forecast (10 days) - requires "extended-forecast" feature flag
    /// </summary>
    Task<IEnumerable<WeatherForecast>> GetExtendedForecastAsync();

    /// <summary>
    /// Gets standard weather forecast (5 days) - always available
    /// </summary>
    Task<IEnumerable<WeatherForecast>> GetStandardForecastAsync();

    /// <summary>
    /// Gets premium weather data - requires "premium-weather" feature flag
    /// If flag is disabled, returns null
    /// </summary>
    Task<PremiumWeatherData?> GetPremiumWeatherDataAsync();
}

