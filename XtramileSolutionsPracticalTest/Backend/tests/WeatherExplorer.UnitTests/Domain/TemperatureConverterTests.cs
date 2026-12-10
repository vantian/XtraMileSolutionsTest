using WeatherExplorer.Api.Domain.Services;

namespace WeatherExplorer.UnitTests.Domain;

/// <summary>
/// Assessment §4: temperature conversion edge cases (freezing, boiling, negative) plus fractional and invalid input.
/// </summary>
public sealed class TemperatureConverterTests
{
    private const double Tolerance = 1e-9;

    /// <summary>Reference points whose Celsius values are exact or well known.</summary>
    [Theory]
    [InlineData(32d, 0d)]                   // freezing point of water
    [InlineData(212d, 100d)]                // boiling point of water at sea level
    [InlineData(-40d, -40d)]                // the scales intersect; negative input
    [InlineData(0d, -17.777777777777778)]   // repeating decimal must keep full precision
    [InlineData(98.6d, 37d)]                // fractional input (body temperature)
    [InlineData(-459.67d, -273.15d)]        // absolute zero is the lowest accepted value
    [InlineData(77.5d, 25.27777777777778)]  // arbitrary fractional reading
    public void FahrenheitToCelsius_KnownValues_ReturnsExpectedCelsius(double fahrenheit, double expectedCelsius)
    {
        // Act
        var celsius = TemperatureConverter.FahrenheitToCelsius(fahrenheit);

        // Assert
        Assert.Equal(expectedCelsius, celsius, Tolerance);
    }

    /// <summary>Corrupt provider data must be rejected rather than converted into a misleading value.</summary>
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-459.68d)] // just below absolute zero
    public void FahrenheitToCelsius_InvalidValue_Throws(double fahrenheit)
    {
        // Act + Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => TemperatureConverter.FahrenheitToCelsius(fahrenheit));
    }
}
