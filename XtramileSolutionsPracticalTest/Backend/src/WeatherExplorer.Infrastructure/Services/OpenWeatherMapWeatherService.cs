using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Application.Modules.Weather.Services;
using WeatherExplorer.Api.Domain.Services;
using WeatherExplorer.Api.Infrastructure.Options;

namespace WeatherExplorer.Api.Infrastructure.Services;

/// <summary>
/// <see cref="IWeatherService"/> backed by OpenWeatherMap Current Weather
/// (<c>GET data/2.5/weather?q={city},{country}&amp;units=imperial&amp;appid={key}</c>).
/// Imperial units are requested so the Application layer performs the Fahrenheit→Celsius conversion the assessment requires.
/// <para>
/// Security: the API key travels only in the query string. The request URI is never logged (the client's default
/// HTTP logging is removed in DI) and never placed in exception messages. A missing or placeholder key short-circuits
/// with "unavailable" so no request is sent with an invalid credential.
/// </para>
/// </summary>
/// <param name="httpClient">Typed client with base address, timeouts and retries configured in DI.</param>
/// <param name="options">Provider options (API key).</param>
/// <param name="logger">Structured logger.</param>
public sealed partial class OpenWeatherMapWeatherService(
    HttpClient httpClient,
    IOptions<OpenWeatherMapOptions> options,
    ILogger<OpenWeatherMapWeatherService> logger) : IWeatherService
{
    private const string ProviderName = "Weather provider";

    /// <inheritdoc />
    public Task<WeatherObservation?> GetCurrentWeatherAsync(string cityName, string countryCode, CancellationToken cancellationToken)
    {
        var apiKey = options.Value.ApiKey;
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey == OpenWeatherMapOptions.PlaceholderApiKey)
        {
            LogMissingApiKey(logger);
            throw new UpstreamServiceException(ProviderName, UpstreamFailureKind.Unavailable, $"{ProviderName} is not configured.");
        }

        return ProviderCall.ExecuteAsync(ProviderName, ct => FetchAsync(cityName, countryCode, apiKey, ct), cancellationToken);
    }

    /// <summary>Sends the request and maps the response; 400/404 mean the provider cannot resolve the location.</summary>
    private async Task<WeatherObservation?> FetchAsync(string cityName, string countryCode, string apiKey, CancellationToken cancellationToken)
    {
        // Each user-supplied component is escaped separately; the comma separating city and country must stay literal.
        var requestUri = new Uri(
            $"data/2.5/weather?q={Uri.EscapeDataString(cityName)},{Uri.EscapeDataString(countryCode)}&units=imperial&appid={Uri.EscapeDataString(apiKey)}",
            UriKind.Relative);

        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            LogLocationNotFound(logger, cityName, countryCode, (int)response.StatusCode);
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            LogProviderStatus(logger, (int)response.StatusCode, cityName, countryCode);
            throw ProviderCall.UnexpectedStatus(ProviderName, response.StatusCode);
        }

        var payload = await response.Content.ReadFromJsonAsync<OwmResponse>(JsonSerializerOptions.Web, cancellationToken);
        return Map(payload) ?? throw ProviderCall.InvalidPayload(ProviderName);
    }

    /// <summary>
    /// Maps the wire format to the provider-neutral observation. Required values (time, temperature, pressure, wind speed,
    /// condition) must be present and physically plausible, otherwise <see langword="null"/> signals a malformed payload.
    /// Optional values stay <see langword="null"/> when absent.
    /// </summary>
    private static WeatherObservation? Map(OwmResponse? payload)
    {
        if (payload is not
            {
                Dt: { } dt,
                Main: { Temp: { } temp, Pressure: { } pressure } main,
                Wind: { Speed: { } windSpeed } wind,
                Weather: [{ Main: { } sky } condition, ..],
            }
            || !double.IsFinite(temp) || temp < TemperatureConverter.AbsoluteZeroFahrenheit
            || !double.IsFinite(windSpeed) || windSpeed < 0
            || !double.IsFinite(pressure))
        {
            return null;
        }

        return new WeatherObservation(
            CityName: payload.Name ?? string.Empty,
            CountryCode: payload.Sys?.Country ?? string.Empty,
            ObservedAtUtc: FromUnix(dt),
            TemperatureFahrenheit: temp,
            FeelsLikeFahrenheit: main.FeelsLike is { } feelsLike && double.IsFinite(feelsLike) && feelsLike >= TemperatureConverter.AbsoluteZeroFahrenheit ? feelsLike : null,
            WindSpeedMph: windSpeed,
            WindDirectionDegrees: wind.Deg is { } deg && double.IsFinite(deg) ? deg : null,
            VisibilityMeters: payload.Visibility,
            PressureHpa: pressure,
            RelativeHumidityPercent: main.Humidity,
            SkyCondition: sky,
            Description: ToSentenceCase(condition.Description ?? sky),
            SunriseUtc: payload.Sys?.Sunrise is { } sunrise ? FromUnix(sunrise) : null,
            SunsetUtc: payload.Sys?.Sunset is { } sunset ? FromUnix(sunset) : null);
    }

    private static DateTime FromUnix(long seconds) => DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;

    /// <summary>OpenWeatherMap descriptions are lowercase ("broken clouds"); capitalize the first letter for display.</summary>
    private static string ToSentenceCase(string text) =>
        text.Length == 0 ? text : string.Concat(char.ToUpper(text[0], CultureInfo.InvariantCulture).ToString(), text[1..]);

    [LoggerMessage(Level = LogLevel.Error, Message = "Weather provider API key is missing or still the placeholder; set OpenWeatherMap__ApiKey")]
    private static partial void LogMissingApiKey(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Weather provider could not resolve {CityName}, {CountryCode} (HTTP {StatusCode})")]
    private static partial void LogLocationNotFound(ILogger logger, string cityName, string countryCode, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Weather provider returned HTTP {StatusCode} for {CityName}, {CountryCode}")]
    private static partial void LogProviderStatus(ILogger logger, int statusCode, string cityName, string countryCode);

    /// <summary>Subset of the Current Weather response that the API uses.</summary>
    private sealed record OwmResponse(
        IReadOnlyList<OwmCondition>? Weather,
        OwmMain? Main,
        int? Visibility,
        OwmWind? Wind,
        long? Dt,
        OwmSys? Sys,
        string? Name);

    /// <summary><c>weather[]</c> entry, e.g. <c>{"main":"Clouds","description":"broken clouds"}</c>.</summary>
    private sealed record OwmCondition(string? Main, string? Description);

    /// <summary><c>main</c> block: temperatures in °F (imperial), pressure in hPa, humidity in %.</summary>
    private sealed record OwmMain(
        double? Temp,
        [property: JsonPropertyName("feels_like")] double? FeelsLike,
        double? Pressure,
        double? Humidity);

    /// <summary><c>wind</c> block: speed in mph (imperial), bearing in degrees.</summary>
    private sealed record OwmWind(double? Speed, double? Deg);

    /// <summary><c>sys</c> block: country code and sunrise/sunset as Unix seconds (UTC).</summary>
    private sealed record OwmSys(string? Country, long? Sunrise, long? Sunset);
}
