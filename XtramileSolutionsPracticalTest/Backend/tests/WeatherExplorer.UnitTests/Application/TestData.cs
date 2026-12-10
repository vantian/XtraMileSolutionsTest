using NSubstitute;
using WeatherExplorer.Api.Application.Modules.Countries.Dtos;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Application.Modules.Weather.Services;

namespace WeatherExplorer.UnitTests.Application;

/// <summary>Shared fakes and builders for Application tests. Everything is in-memory; nothing touches the network.</summary>
internal static class TestData
{
    /// <summary>Fixed "now" used by every test that needs a clock.</summary>
    public static readonly DateTime NowUtc = new(2026, 12, 10, 5, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Country service fake that knows Indonesia (Bogor, Jakarta) and the United States (Boston).
    /// Any other country returns <see langword="null"/> cities, which is how the real provider signals "unknown country".
    /// </summary>
    public static ICountryService CountryService()
    {
        var service = Substitute.For<ICountryService>();
        service.GetCountriesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<CountryDto>>([new("ID", "Indonesia"), new("US", "United States")]));
        service.GetCitiesAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<string>?>(null));
        service.GetCitiesAsync("ID", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<string>?>(["Bogor", "Jakarta"]));
        service.GetCitiesAsync("US", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<string>?>(["Boston"]));
        return service;
    }

    /// <summary>A complete imperial observation for Bogor during daytime; tests override individual fields with <c>with</c>.</summary>
    public static WeatherObservation Observation() => new(
        CityName: "Bogor",
        CountryCode: "ID",
        ObservedAtUtc: NowUtc,
        TemperatureFahrenheit: 77d,
        FeelsLikeFahrenheit: 80d,
        WindSpeedMph: 10d,
        WindDirectionDegrees: 200d,
        VisibilityMeters: 10000,
        PressureHpa: 1012d,
        RelativeHumidityPercent: 50d,
        SkyCondition: "Clouds",
        Description: "broken clouds",
        SunriseUtc: NowUtc.AddHours(-6),
        SunsetUtc: NowUtc.AddHours(6));
}

/// <summary>Deterministic clock for handlers that stamp UTC timestamps.</summary>
/// <param name="utcNow">The instant to report.</param>
internal sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
{
    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
}
