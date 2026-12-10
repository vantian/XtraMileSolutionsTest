namespace XtrailePraticalTest.Domain.Services;

public static class TemperatureConverter {

    private const double FreezingPointFahrenheit = 32;
    private const double MagnusTemperatureCoefficient = 17.62;
    private const double MagnusTemperatureOffsetCelsius = 243.12;
    public const double MaxRelativeHumidityPercent = 100;

    public static double FahrenheitToCelsius(double fahrenheit) => (fahrenheit - FreezingPointFahrenheit) * 5 / 9;

    public static double CelsiusToFahrenheit(double celsius) => celsius * 9 / 5 + FreezingPointFahrenheit;

    public static double DewPointCelsius(double temperatureCelsius, double relativeHumidityPercent) {
        if (relativeHumidityPercent is <= 0 or > MaxRelativeHumidityPercent) {
            throw new ArgumentOutOfRangeException(nameof(relativeHumidityPercent), "Relative humidity must be greater than 0 and at most 100.");
        }

        var humidityFraction = relativeHumidityPercent / MaxRelativeHumidityPercent;
        var gamma = Math.Log(humidityFraction)
            + MagnusTemperatureCoefficient * temperatureCelsius / (MagnusTemperatureOffsetCelsius + temperatureCelsius);

        return MagnusTemperatureOffsetCelsius * gamma / (MagnusTemperatureCoefficient - gamma);
    }
}
