namespace WeatherExplorer.Api.Domain.Services;

/// <summary>
/// Converts provider temperatures (OpenWeatherMap is queried with imperial units) from Fahrenheit to Celsius.
/// Full double precision is preserved; rounding is a presentation concern.
/// </summary>
public static class TemperatureConverter
{
    /// <summary>Absolute zero in Fahrenheit; physically impossible readings below it indicate corrupt provider data.</summary>
    public const double AbsoluteZeroFahrenheit = -459.67;

    /// <summary>
    /// Converts using <c>(°F − 32) × 5 / 9</c>.
    /// </summary>
    /// <param name="fahrenheit">Temperature in degrees Fahrenheit.</param>
    /// <returns>Temperature in degrees Celsius.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown for NaN, infinity or values below absolute zero, so malformed upstream data fails loudly instead of rendering nonsense.
    /// </exception>
    public static double FahrenheitToCelsius(double fahrenheit)
    {
        if (!double.IsFinite(fahrenheit) || fahrenheit < AbsoluteZeroFahrenheit)
        {
            throw new ArgumentOutOfRangeException(nameof(fahrenheit), fahrenheit, "Temperature must be a finite value at or above absolute zero.");
        }

        return (fahrenheit - 32d) * 5d / 9d;
    }
}
