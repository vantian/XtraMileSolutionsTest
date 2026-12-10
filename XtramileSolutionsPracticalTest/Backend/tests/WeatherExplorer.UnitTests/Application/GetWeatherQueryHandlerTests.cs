using NSubstitute;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Application.Modules.Weather.Queries;
using WeatherExplorer.Api.Application.Modules.Weather.Services;

namespace WeatherExplorer.UnitTests.Application;

/// <summary>
/// Weather query handler in isolation: unit conversion, every assessment payload field, optional values and not-found paths.
/// </summary>
public sealed class GetWeatherQueryHandlerTests
{
    private readonly IWeatherService _weatherService = Substitute.For<IWeatherService>();

    private GetWeatherQueryHandler CreateHandler(WeatherObservation? observation)
    {
        _weatherService.GetCurrentWeatherAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(observation));
        return new GetWeatherQueryHandler(TestData.CountryService(), _weatherService);
    }

    /// <summary>All required metrics are present, converted from imperial and rounded to 2 decimals.</summary>
    [Fact]
    public async Task Handle_CompleteObservation_MapsAllMetrics()
    {
        // Arrange
        var handler = CreateHandler(TestData.Observation());

        // Act
        var dto = await handler.Handle(new GetWeatherQuery("Bogor", "ID"), TestContext.Current.CancellationToken);

        // Assert: location and time
        Assert.Equal("Bogor", dto.CityName);
        Assert.Equal("ID", dto.CountryCode);
        Assert.Equal("Indonesia", dto.CountryName);
        Assert.Equal(TestData.NowUtc, dto.ObservedAtUtc);
        Assert.Equal(DateTimeKind.Utc, dto.ObservedAtUtc.Kind);

        // Assert: temperature in both scales (77 °F = 25 °C; 80 °F = 26.67 °C)
        Assert.Equal(77d, dto.TemperatureFahrenheit);
        Assert.Equal(25d, dto.TemperatureCelsius);
        Assert.Equal(26.67d, dto.FeelsLikeCelsius);

        // Assert: wind (10 mph = 16.09 km/h; 200° = SSW), visibility, pressure, sky
        Assert.Equal(16.09d, dto.WindSpeedKmh);
        Assert.Equal(200d, dto.WindDirectionDegrees);
        Assert.Equal("SSW", dto.WindDirection);
        Assert.Equal(10000, dto.VisibilityMeters);
        Assert.Equal(1012d, dto.PressureHpa);
        Assert.Equal("Clouds", dto.SkyCondition);
        Assert.Equal("broken clouds", dto.Description);

        // Assert: humidity and Magnus dew point estimate (25 °C at 50 % ≈ 13.85 °C)
        Assert.Equal(50d, dto.RelativeHumidity);
        Assert.Equal(13.85d, dto.DewPointCelsius);
        Assert.True(dto.DewPointIsEstimated);
        Assert.True(dto.IsDaytime);
    }

    /// <summary>Inputs are normalized before reaching the provider: trimmed city, uppercase country.</summary>
    [Fact]
    public async Task Handle_UnnormalizedInput_CallsProviderWithNormalizedValues()
    {
        // Arrange
        var handler = CreateHandler(TestData.Observation());

        // Act
        var dto = await handler.Handle(new GetWeatherQuery("  Bogor ", "id"), TestContext.Current.CancellationToken);

        // Assert
        await _weatherService.Received(1).GetCurrentWeatherAsync("Bogor", "ID", Arg.Any<CancellationToken>());
        Assert.Equal("Bogor", dto.CityName);
    }

    /// <summary>Missing optional provider values stay null; dew point is not fabricated without humidity.</summary>
    [Fact]
    public async Task Handle_MissingOptionalValues_ReturnsNullsWithoutFabrication()
    {
        // Arrange
        var handler = CreateHandler(TestData.Observation() with
        {
            FeelsLikeFahrenheit = null,
            WindDirectionDegrees = null,
            VisibilityMeters = null,
            RelativeHumidityPercent = null,
            SunriseUtc = null,
        });

        // Act
        var dto = await handler.Handle(new GetWeatherQuery("Bogor", "ID"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(dto.FeelsLikeCelsius);
        Assert.Null(dto.WindDirectionDegrees);
        Assert.Null(dto.WindDirection);
        Assert.Null(dto.VisibilityMeters);
        Assert.Null(dto.RelativeHumidity);
        Assert.Null(dto.DewPointCelsius);
        Assert.False(dto.DewPointIsEstimated);
        Assert.Null(dto.IsDaytime);
    }

    /// <summary>Observations at or after sunset, or before sunrise, are night.</summary>
    [Theory]
    [InlineData(-1, 1, true)]  // between sunrise and sunset
    [InlineData(-10, -1, false)] // after sunset
    [InlineData(1, 10, false)] // before sunrise
    [InlineData(-5, 0, false)] // exactly at sunset (exclusive bound)
    public async Task Handle_SunTimes_DerivesDayNight(int sunriseOffsetHours, int sunsetOffsetHours, bool expectedDaytime)
    {
        // Arrange
        var handler = CreateHandler(TestData.Observation() with
        {
            SunriseUtc = TestData.NowUtc.AddHours(sunriseOffsetHours),
            SunsetUtc = TestData.NowUtc.AddHours(sunsetOffsetHours),
        });

        // Act
        var dto = await handler.Handle(new GetWeatherQuery("Bogor", "ID"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expectedDaytime, dto.IsDaytime);
    }

    /// <summary>Unknown country is reported before any weather provider call is made.</summary>
    [Fact]
    public async Task Handle_UnknownCountry_ThrowsNotFoundWithoutCallingWeatherProvider()
    {
        // Arrange
        var handler = CreateHandler(TestData.Observation());

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetWeatherQuery("Paris", "FR"), TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.Equal("Country", exception.ResourceName);
        await _weatherService.DidNotReceive().GetCurrentWeatherAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    /// <summary>A city the provider does not know maps to 404.</summary>
    [Fact]
    public async Task Handle_UnknownCity_ThrowsNotFound()
    {
        // Arrange
        var handler = CreateHandler(null);

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetWeatherQuery("Atlantis", "ID"), TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.Equal("Weather location", exception.ResourceName);
    }

    /// <summary>Provider failures are not swallowed or re-wrapped; Presentation maps them to 502/503/504.</summary>
    [Fact]
    public async Task Handle_ProviderFailure_PropagatesUpstreamException()
    {
        // Arrange
        _weatherService.GetCurrentWeatherAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<WeatherObservation?>(
                new UpstreamServiceException("OpenWeatherMap", UpstreamFailureKind.Timeout, "Timed out.")));
        var handler = new GetWeatherQueryHandler(TestData.CountryService(), _weatherService);

        // Act
        var exception = await Assert.ThrowsAsync<UpstreamServiceException>(
            () => handler.Handle(new GetWeatherQuery("Bogor", "ID"), TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.Equal(UpstreamFailureKind.Timeout, exception.Kind);
    }
}
