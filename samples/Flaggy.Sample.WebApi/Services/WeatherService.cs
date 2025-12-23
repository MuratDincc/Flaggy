using Flaggy.AspectOriented.Attributes;

namespace Flaggy.Sample.WebApi.Services;

/// <summary>
/// Weather forecast model
/// </summary>
public record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

/// <summary>
/// Weather service implementation demonstrating aspect-oriented feature flags
/// </summary>
public class WeatherService : IWeatherService
{
    private readonly string[] _summaries = new[]
    {
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    };

    /// <summary>
    /// This method will only execute if "extended-forecast" feature flag is enabled.
    /// If disabled, it will throw FeatureFlagDisabledException by default.
    /// </summary>
    [IsEnabled("extended-forecast")]
    public async Task<IEnumerable<WeatherForecast>> GetExtendedForecastAsync()
    {
        // Simulate async operation
        await Task.Delay(100);

        return Enumerable.Range(1, 10).Select(index =>
            new WeatherForecast
            (
                DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                Random.Shared.Next(-20, 55),
                _summaries[Random.Shared.Next(_summaries.Length)]
            ));
    }

    /// <summary>
    /// Standard forecast - no feature flag required, always available
    /// </summary>
    public async Task<IEnumerable<WeatherForecast>> GetStandardForecastAsync()
    {
        await Task.Delay(50);

        return Enumerable.Range(1, 5).Select(index =>
            new WeatherForecast
            (
                DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                Random.Shared.Next(-20, 55),
                _summaries[Random.Shared.Next(_summaries.Length)]
            ));
    }

    /// <summary>
    /// Premium weather data - requires "premium-weather" feature flag.
    /// If disabled, returns null (ReturnDefault behavior).
    /// </summary>
    [IsEnabled("premium-weather", Behavior = FeatureFlagDisabledBehavior.ReturnDefault)]
    public async Task<PremiumWeatherData?> GetPremiumWeatherDataAsync()
    {
        await Task.Delay(150);

        return new PremiumWeatherData
        {
            Temperature = Random.Shared.Next(-20, 55),
            Humidity = Random.Shared.Next(30, 90),
            Pressure = Random.Shared.Next(980, 1020),
            WindSpeed = Random.Shared.Next(0, 50),
            Description = "Premium weather data with detailed analysis"
        };
    }
}

/// <summary>
/// Premium weather data model
/// </summary>
public class PremiumWeatherData
{
    public int Temperature { get; set; }
    public int Humidity { get; set; }
    public int Pressure { get; set; }
    public int WindSpeed { get; set; }
    public string Description { get; set; } = string.Empty;
}

