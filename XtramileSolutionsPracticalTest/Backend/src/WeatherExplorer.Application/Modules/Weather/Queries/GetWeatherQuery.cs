using FluentValidation;
using Mediator;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Application.Common.Validation;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Application.Modules.Weather.Dtos;
using WeatherExplorer.Api.Application.Modules.Weather.Services;
using WeatherExplorer.Api.Domain.Entities;
using WeatherExplorer.Api.Domain.Services;
using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.Api.Application.Modules.Weather.Queries;

/// <summary>
/// Query behind <c>GET /api/weather/{cityName}?countryCode=</c> (FR-03/FR-05).
/// The country code is required to disambiguate identically named cities (PRD §13, decision D-03).
/// </summary>
/// <param name="CityName">City from the route.</param>
/// <param name="CountryCode">ISO alpha-2 code from the query string.</param>
public sealed record GetWeatherQuery(string CityName, string CountryCode) : IQuery<WeatherDto>;

/// <summary>Validates city and country input before any provider call.</summary>
public sealed class GetWeatherQueryValidator : AbstractValidator<GetWeatherQuery>
{
    /// <summary>Configures the rules.</summary>
    public GetWeatherQueryValidator()
    {
        RuleFor(q => q.CityName).MustBeRequiredText(WeatherNote.MaxCityNameLength);
        RuleFor(q => q.CountryCode).MustBeCountryCode();
    }
}

/// <summary>
/// Retrieves current weather and builds the response:
/// <list type="number">
/// <item>Resolves the country display name (unknown country → 404).</item>
/// <item>Fetches the imperial observation from <see cref="IWeatherService"/> (unknown city → 404).</item>
/// <item>Converts °F→°C and mph→km/h, resolves the compass label and estimates dew point using Domain services.</item>
/// <item>Derives day/night from sunrise/sunset and rounds values for presentation.</item>
/// </list>
/// </summary>
/// <param name="countryService">Location provider (country names).</param>
/// <param name="weatherService">Weather provider.</param>
public sealed class GetWeatherQueryHandler(ICountryService countryService, IWeatherService weatherService)
    : IQueryHandler<GetWeatherQuery, WeatherDto>
{
    private const int PresentationDecimals = 2;

    /// <summary>Executes the query.</summary>
    /// <param name="query">Validated query.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Complete weather metrics.</returns>
    /// <exception cref="NotFoundException">Unknown country or location.</exception>
    public async ValueTask<WeatherDto> Handle(GetWeatherQuery query, CancellationToken cancellationToken)
    {
        var countryCode = CountryCode.Create(query.CountryCode).Value;
        var cityName = query.CityName.Trim();

        var countries = await countryService.GetCountriesAsync(cancellationToken);
        var country = countries.FirstOrDefault(c => string.Equals(c.Code, countryCode, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException("Country", countryCode);

        var observation = await weatherService.GetCurrentWeatherAsync(cityName, countryCode, cancellationToken)
            ?? throw new NotFoundException("Weather location", $"{cityName}, {countryCode}");

        return Map(observation, cityName, countryCode, country.Name.Trim());
    }

    /// <summary>
    /// Explicit mapping from provider units to the response contract. The requested city name is echoed back
    /// (the provider may return a localized variant) so the UI shows what the user selected.
    /// </summary>
    private static WeatherDto Map(WeatherObservation observation, string cityName, string countryCode, string countryName)
    {
        var celsius = TemperatureConverter.FahrenheitToCelsius(observation.TemperatureFahrenheit);
        double? feelsLikeCelsius = observation.FeelsLikeFahrenheit is { } feelsLike
            ? TemperatureConverter.FahrenheitToCelsius(feelsLike)
            : null;

        // Dew point uses the unrounded Celsius value so presentation rounding never compounds.
        var dewPoint = DewPointCalculator.EstimateCelsius(celsius, observation.RelativeHumidityPercent);

        return new WeatherDto(
            CityName: cityName,
            CountryCode: countryCode,
            CountryName: countryName,
            ObservedAtUtc: DateTime.SpecifyKind(observation.ObservedAtUtc, DateTimeKind.Utc),
            TemperatureFahrenheit: Round(observation.TemperatureFahrenheit),
            TemperatureCelsius: Round(celsius),
            FeelsLikeCelsius: Round(feelsLikeCelsius),
            WindSpeedKmh: Round(WindSpeedConverter.MilesPerHourToKilometresPerHour(observation.WindSpeedMph)),
            WindDirectionDegrees: observation.WindDirectionDegrees,
            WindDirection: observation.WindDirectionDegrees is { } degrees ? WindDirectionResolver.ToCompassPoint(degrees) : null,
            VisibilityMeters: observation.VisibilityMeters,
            PressureHpa: observation.PressureHpa,
            SkyCondition: observation.SkyCondition,
            Description: observation.Description,
            DewPointCelsius: Round(dewPoint),
            DewPointIsEstimated: dewPoint.HasValue,
            RelativeHumidity: observation.RelativeHumidityPercent,
            IsDaytime: ResolveIsDaytime(observation));
    }

    /// <summary>Daytime means the observation falls within [sunrise, sunset); unknown when either bound is missing.</summary>
    private static bool? ResolveIsDaytime(WeatherObservation observation) =>
        observation is { SunriseUtc: { } sunrise, SunsetUtc: { } sunset }
            ? observation.ObservedAtUtc >= sunrise && observation.ObservedAtUtc < sunset
            : null;

    private static double Round(double value) => Math.Round(value, PresentationDecimals, MidpointRounding.AwayFromZero);

    private static double? Round(double? value) => value is { } v ? Round(v) : null;
}
