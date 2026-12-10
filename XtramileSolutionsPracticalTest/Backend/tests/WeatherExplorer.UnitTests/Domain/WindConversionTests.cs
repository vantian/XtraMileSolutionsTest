using WeatherExplorer.Api.Domain.Services;

namespace WeatherExplorer.UnitTests.Domain;

/// <summary>
/// Wind speed unit conversion and compass-point resolution, including sector boundaries and out-of-range bearings.
/// </summary>
public sealed class WindConversionTests
{
    /// <summary>mph → km/h uses the exact factor 1.609344.</summary>
    [Theory]
    [InlineData(0d, 0d)]
    [InlineData(1d, 1.609344)]
    [InlineData(10.5d, 16.898112)]
    [InlineData(100d, 160.9344)]
    public void MilesPerHourToKilometresPerHour_ValidSpeed_Converts(double mph, double expectedKmh)
    {
        // Act
        var kmh = WindSpeedConverter.MilesPerHourToKilometresPerHour(mph);

        // Assert
        Assert.Equal(expectedKmh, kmh, 1e-9);
    }

    /// <summary>Negative or non-finite speeds indicate corrupt provider data.</summary>
    [Theory]
    [InlineData(-0.1d)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void MilesPerHourToKilometresPerHour_InvalidSpeed_Throws(double mph)
    {
        // Act + Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => WindSpeedConverter.MilesPerHourToKilometresPerHour(mph));
    }

    /// <summary>Cardinal/intercardinal points, sector edges (±11.25°) and normalization of negative and >360° bearings.</summary>
    [Theory]
    [InlineData(0d, "N")]
    [InlineData(11.24d, "N")]
    [InlineData(11.25d, "NNE")]
    [InlineData(45d, "NE")]
    [InlineData(90d, "E")]
    [InlineData(180d, "S")]
    [InlineData(202.5d, "SSW")]
    [InlineData(270d, "W")]
    [InlineData(348.74d, "NNW")]
    [InlineData(348.75d, "N")]
    [InlineData(359.9d, "N")]
    [InlineData(360d, "N")]
    [InlineData(-10d, "N")]
    [InlineData(-90d, "W")]
    [InlineData(450d, "E")]
    public void ToCompassPoint_Bearing_ReturnsSixteenPointLabel(double degrees, string expected)
    {
        // Act
        var label = WindDirectionResolver.ToCompassPoint(degrees);

        // Assert
        Assert.Equal(expected, label);
    }

    /// <summary>NaN cannot be mapped to a direction.</summary>
    [Fact]
    public void ToCompassPoint_NaN_Throws()
    {
        // Act + Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => WindDirectionResolver.ToCompassPoint(double.NaN));
    }
}
