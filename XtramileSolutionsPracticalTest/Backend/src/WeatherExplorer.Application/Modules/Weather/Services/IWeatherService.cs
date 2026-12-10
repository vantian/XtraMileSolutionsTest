namespace WeatherExplorer.Api.Application.Modules.Weather.Services;

/// <summary>
/// Current-weather provider abstraction required by the assessment (§2: "behind an IWeatherService abstraction").
/// Implemented in Infrastructure for OpenWeatherMap with imperial units; tests substitute fakes.
/// </summary>
public interface IWeatherService
{
    /// <summary>Fetches the latest observation for a city.</summary>
    /// <param name="cityName">Trimmed city name.</param>
    /// <param name="countryCode">Uppercase ISO alpha-2 code used to disambiguate the city.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>The observation in imperial units, or <see langword="null"/> when the provider does not know the location.</returns>
    /// <exception cref="Common.Exceptions.UpstreamServiceException">Provider failure (unavailable, timeout or malformed).</exception>
    Task<WeatherObservation?> GetCurrentWeatherAsync(string cityName, string countryCode, CancellationToken cancellationToken);
}

/// <summary>
/// Provider-neutral raw observation in <b>imperial</b> units. Conversion to metric happens in the Application handler
/// via Domain services, which satisfies the assessment rule that Fahrenheit input is converted in domain/application.
/// Optional values are <see langword="null"/> when the provider omitted them; they are never fabricated.
/// </summary>
/// <param name="CityName">City name as reported by the provider.</param>
/// <param name="CountryCode">ISO alpha-2 country code as reported by the provider.</param>
/// <param name="ObservedAtUtc">Observation instant (UTC).</param>
/// <param name="TemperatureFahrenheit">Air temperature, °F.</param>
/// <param name="FeelsLikeFahrenheit">Apparent temperature, °F.</param>
/// <param name="WindSpeedMph">Wind speed, mph.</param>
/// <param name="WindDirectionDegrees">Meteorological wind bearing, degrees.</param>
/// <param name="VisibilityMeters">Visibility, metres.</param>
/// <param name="PressureHpa">Sea-level atmospheric pressure, hPa.</param>
/// <param name="RelativeHumidityPercent">Relative humidity, percent.</param>
/// <param name="SkyCondition">Short condition group, e.g. <c>Clear</c>, <c>Clouds</c>, <c>Rain</c>.</param>
/// <param name="Description">Longer description, e.g. <c>broken clouds</c>.</param>
/// <param name="SunriseUtc">Local sunrise (UTC) used to derive day/night.</param>
/// <param name="SunsetUtc">Local sunset (UTC) used to derive day/night.</param>
public sealed record WeatherObservation(
    string CityName,
    string CountryCode,
    DateTime ObservedAtUtc,
    double TemperatureFahrenheit,
    double? FeelsLikeFahrenheit,
    double WindSpeedMph,
    double? WindDirectionDegrees,
    int? VisibilityMeters,
    double PressureHpa,
    double? RelativeHumidityPercent,
    string SkyCondition,
    string Description,
    DateTime? SunriseUtc,
    DateTime? SunsetUtc);
