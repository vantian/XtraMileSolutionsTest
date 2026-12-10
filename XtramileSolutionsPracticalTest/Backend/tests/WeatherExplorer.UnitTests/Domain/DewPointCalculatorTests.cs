using WeatherExplorer.Api.Domain.Services;

namespace WeatherExplorer.UnitTests.Domain;

/// <summary>
/// Dew point estimation (Magnus approximation): saturation, reference points and every "cannot compute" branch.
/// </summary>
public sealed class DewPointCalculatorTests
{
    /// <summary>At 100 % humidity the air is saturated, so dew point equals air temperature exactly (ln 1 = 0).</summary>
    [Theory]
    [InlineData(-10d)]
    [InlineData(0d)]
    [InlineData(25.5d)]
    public void EstimateCelsius_SaturatedAir_EqualsTemperature(double temperatureCelsius)
    {
        // Act
        var dewPoint = DewPointCalculator.EstimateCelsius(temperatureCelsius, 100d);

        // Assert
        Assert.NotNull(dewPoint);
        Assert.Equal(temperatureCelsius, dewPoint.Value, 1e-9);
    }

    /// <summary>
    /// Reference values computed from the Magnus formula with a = 17.62, b = 243.12;
    /// they agree with standard psychrometric tables to within about 0.1 °C.
    /// </summary>
    [Theory]
    [InlineData(20d, 50d, 9.2554)]
    [InlineData(30d, 70d, 23.9273)]
    [InlineData(-5d, 80d, -7.9174)]
    public void EstimateCelsius_ReferenceConditions_ReturnsMagnusValue(double temperatureCelsius, double humidity, double expected)
    {
        // Act
        var dewPoint = DewPointCalculator.EstimateCelsius(temperatureCelsius, humidity);

        // Assert
        Assert.NotNull(dewPoint);
        Assert.Equal(expected, dewPoint.Value, 1e-3);
    }

    /// <summary>Dew point can never exceed air temperature for unsaturated air.</summary>
    [Fact]
    public void EstimateCelsius_UnsaturatedAir_IsBelowTemperature()
    {
        // Act
        var dewPoint = DewPointCalculator.EstimateCelsius(18d, 42d);

        // Assert
        Assert.NotNull(dewPoint);
        Assert.True(dewPoint.Value < 18d);
    }

    /// <summary>Missing, zero (ln 0 undefined), negative, above-100 or non-finite humidity yields null instead of a fabricated value.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(0d)]
    [InlineData(-5d)]
    [InlineData(100.1d)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void EstimateCelsius_InvalidOrMissingHumidity_ReturnsNull(double? humidity)
    {
        // Act
        var dewPoint = DewPointCalculator.EstimateCelsius(20d, humidity);

        // Assert
        Assert.Null(dewPoint);
    }

    /// <summary>A non-finite temperature cannot produce a meaningful estimate.</summary>
    [Fact]
    public void EstimateCelsius_NonFiniteTemperature_ReturnsNull()
    {
        // Act + Assert
        Assert.Null(DewPointCalculator.EstimateCelsius(double.NaN, 50d));
    }
}
