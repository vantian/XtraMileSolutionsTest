namespace XtrailePraticalTest.Application.Features.Weather.Models;

public sealed record WeatherObservation(
    string City,
    string Country,
    DateTime ObservedAtUtc,
    double TemperatureFahrenheit,
    double HumidityPercent,
    double PressureHpa,
    int? VisibilityMeters,
    double WindSpeedMph,
    double? WindDirectionDegrees,
    string SkyCondition,
    string Description);
