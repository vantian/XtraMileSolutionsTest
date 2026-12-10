namespace WeatherExplorer.Api.Domain.Services;

/// <summary>
/// Estimates dew point from air temperature and relative humidity with the Magnus approximation.
/// OpenWeatherMap's Current Weather endpoint does not return dew point, so the API exposes this value as an estimate.
/// </summary>
/// <remarks>
/// Formula (Alduchov–Eskridge coefficients a = 17.62, b = 243.12 °C, accurate to roughly ±0.35 °C between −45 °C and 60 °C):
/// <code>
/// γ  = ln(RH / 100) + a·T / (b + T)
/// Td = b·γ / (a − γ)
/// </code>
/// </remarks>
public static class DewPointCalculator
{
    /// <summary>Magnus coefficient <c>a</c> (dimensionless).</summary>
    public const double MagnusA = 17.62;

    /// <summary>Magnus coefficient <c>b</c> in °C.</summary>
    public const double MagnusB = 243.12;

    /// <summary>
    /// Estimates dew point in Celsius.
    /// Returns <see langword="null"/> rather than throwing when humidity is missing or outside (0, 100]:
    /// the rest of the weather payload is still useful, and the API must not fabricate a value it cannot compute.
    /// Zero humidity is excluded because ln(0) is undefined (the dew point tends to −∞).
    /// </summary>
    /// <param name="temperatureCelsius">Air temperature in °C.</param>
    /// <param name="relativeHumidityPercent">Relative humidity in percent, or <see langword="null"/> when the provider omitted it.</param>
    /// <returns>Estimated dew point in °C, or <see langword="null"/> when it cannot be computed.</returns>
    public static double? EstimateCelsius(double temperatureCelsius, double? relativeHumidityPercent)
    {
        if (relativeHumidityPercent is not { } humidity
            || !double.IsFinite(humidity)
            || humidity <= 0
            || humidity > 100
            || !double.IsFinite(temperatureCelsius))
        {
            return null;
        }

        var gamma = Math.Log(humidity / 100d) + (MagnusA * temperatureCelsius / (MagnusB + temperatureCelsius));
        return MagnusB * gamma / (MagnusA - gamma);
    }
}
