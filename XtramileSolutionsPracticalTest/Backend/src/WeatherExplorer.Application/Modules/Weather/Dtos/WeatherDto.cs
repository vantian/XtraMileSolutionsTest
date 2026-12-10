namespace WeatherExplorer.Api.Application.Modules.Weather.Dtos;

/// <summary>
/// Response of <c>GET /api/weather/{cityName}?countryCode=</c>, covering every metric the assessment requires (§2 Payload).
/// Property names carry their unit so clients never guess. Values are rounded to 2 decimals for presentation only;
/// all calculations run at full precision first.
/// </summary>
/// <param name="CityName">City (location).</param>
/// <param name="CountryCode">ISO alpha-2 country code (location).</param>
/// <param name="CountryName">Country display name (location).</param>
/// <param name="ObservedAtUtc">Observation time in UTC (serialized as ISO-8601 with <c>Z</c>).</param>
/// <param name="TemperatureFahrenheit">Temperature as received from the provider, °F.</param>
/// <param name="TemperatureCelsius">Temperature converted by the Domain, °C.</param>
/// <param name="FeelsLikeCelsius">Apparent temperature, °C, when provided.</param>
/// <param name="WindSpeedKmh">Wind speed, km/h.</param>
/// <param name="WindDirectionDegrees">Wind bearing, degrees, when provided.</param>
/// <param name="WindDirection">16-point compass label, when the bearing is known.</param>
/// <param name="VisibilityMeters">Visibility, metres, when provided.</param>
/// <param name="PressureHpa">Pressure, hPa.</param>
/// <param name="SkyCondition">Sky condition group, e.g. <c>Clear</c>, <c>Clouds</c>.</param>
/// <param name="Description">Detailed condition text.</param>
/// <param name="DewPointCelsius">Dew point, °C; <see langword="null"/> when humidity is unavailable or invalid.</param>
/// <param name="DewPointIsEstimated">
/// <see langword="true"/> when <paramref name="DewPointCelsius"/> was estimated with the Magnus approximation rather than measured.
/// </param>
/// <param name="RelativeHumidity">Relative humidity, percent, when provided.</param>
/// <param name="IsDaytime">Day/night flag derived from sunrise and sunset; <see langword="null"/> when unknown.</param>
public sealed record WeatherDto(
    string CityName,
    string CountryCode,
    string CountryName,
    DateTime ObservedAtUtc,
    double TemperatureFahrenheit,
    double TemperatureCelsius,
    double? FeelsLikeCelsius,
    double WindSpeedKmh,
    double? WindDirectionDegrees,
    string? WindDirection,
    int? VisibilityMeters,
    double PressureHpa,
    string SkyCondition,
    string Description,
    double? DewPointCelsius,
    bool DewPointIsEstimated,
    double? RelativeHumidity,
    bool? IsDaytime);
