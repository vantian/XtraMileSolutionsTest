namespace XtrailePraticalTest.Application.Features.Weather.DTOs;

public sealed record WeatherDto(
    string City,
    string Country,
    DateTime ObservedAtUtc,
    double WindSpeedMph,
    double? WindDirectionDegrees,
    string? WindDirection,
    int? VisibilityMeters,
    double PressureHpa,
    string SkyCondition,
    string Description,
    double TemperatureFahrenheit,
    double TemperatureCelsius,
    double? DewPointFahrenheit,
    double? DewPointCelsius,
    double HumidityPercent);
