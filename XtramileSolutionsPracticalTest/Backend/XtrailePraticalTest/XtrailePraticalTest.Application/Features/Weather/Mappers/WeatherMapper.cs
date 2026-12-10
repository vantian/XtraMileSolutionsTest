using XtrailePraticalTest.Application.Features.Weather.DTOs;
using XtrailePraticalTest.Application.Features.Weather.Models;
using XtrailePraticalTest.Domain.Services;

namespace XtrailePraticalTest.Application.Features.Weather.Mappers;

public static class WeatherMapper {

    private const int TemperatureDecimals = 1;
    private const double FullCircleDegrees = 360;

    private static readonly string[] _compassPoints = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    public static WeatherDto ToDto(this WeatherObservation observation) {
        var temperatureCelsius = TemperatureConverter.FahrenheitToCelsius(observation.TemperatureFahrenheit);

        double? dewPointCelsius = null;
        double? dewPointFahrenheit = null;
        if (observation.HumidityPercent is > 0 and <= TemperatureConverter.MaxRelativeHumidityPercent) {
            var dewPoint = TemperatureConverter.DewPointCelsius(temperatureCelsius, observation.HumidityPercent);
            dewPointCelsius = Math.Round(dewPoint, TemperatureDecimals);
            dewPointFahrenheit = Math.Round(TemperatureConverter.CelsiusToFahrenheit(dewPoint), TemperatureDecimals);
        }

        return new WeatherDto(
            observation.City,
            observation.Country,
            observation.ObservedAtUtc,
            observation.WindSpeedMph,
            observation.WindDirectionDegrees,
            ToCompassPoint(observation.WindDirectionDegrees),
            observation.VisibilityMeters,
            observation.PressureHpa,
            observation.SkyCondition,
            observation.Description,
            Math.Round(observation.TemperatureFahrenheit, TemperatureDecimals),
            Math.Round(temperatureCelsius, TemperatureDecimals),
            dewPointFahrenheit,
            dewPointCelsius,
            observation.HumidityPercent);
    }

    private static string? ToCompassPoint(double? degrees) {
        if (degrees is not { } value) {
            return null;
        }

        var normalizedDegrees = (value % FullCircleDegrees + FullCircleDegrees) % FullCircleDegrees;
        var degreesPerCompassPoint = FullCircleDegrees / _compassPoints.Length;
        var compassIndex = (int)Math.Round(normalizedDegrees / degreesPerCompassPoint) % _compassPoints.Length;

        return _compassPoints[compassIndex];
    }
}
