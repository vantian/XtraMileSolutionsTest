using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using XtrailePraticalTest.Application.Features.Weather.Models;
using XtrailePraticalTest.Application.Interfaces;

namespace XtrailePraticalTest.Infrastructure.Services;

public sealed class OpenWeatherMapService(HttpClient httpClient, IConfiguration configuration) : IWeatherService {

    public async Task<WeatherObservation?> GetCurrentWeatherAsync(string cityName, CancellationToken cancellationToken) {
        var apiKey = configuration["OpenWeatherMap:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey)) {
            throw new InvalidOperationException("'OpenWeatherMap:ApiKey' is not configured.");
        }

        var requestUri = $"data/2.5/weather?q={Uri.EscapeDataString(cityName)}&units=imperial&appid={Uri.EscapeDataString(apiKey)}";

        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest) {
            return null;
        }

        response.EnsureSuccessStatusCode();

        OwmResponse? payload;
        try {
            payload = await response.Content.ReadFromJsonAsync<OwmResponse>(JsonSerializerOptions.Web, cancellationToken);
        }
        catch (JsonException ex) {
            throw new HttpRequestException(HttpRequestError.InvalidResponse, "Weather provider returned malformed JSON.", ex);
        }

        return ToObservation(payload)
            ?? throw new HttpRequestException(HttpRequestError.InvalidResponse, "Weather provider returned an incomplete payload.");
    }

    private static WeatherObservation? ToObservation(OwmResponse? payload) {
        if (payload is not {
                Dt: { } dt,
                Main: { Temp: { } temp, Pressure: { } pressure, Humidity: { } humidity },
                Wind: { Speed: { } windSpeed } wind,
                Weather: [{ Main: { } sky } condition, ..],
            }) {
            return null;
        }

        return new WeatherObservation(
            payload.Name ?? string.Empty,
            payload.Sys?.Country ?? string.Empty,
            DateTimeOffset.FromUnixTimeSeconds(dt).UtcDateTime,
            temp,
            humidity,
            pressure,
            payload.Visibility,
            windSpeed,
            wind.Deg,
            sky,
            condition.Description ?? sky);
    }

    private sealed record OwmResponse(
        IReadOnlyList<OwmCondition>? Weather,
        OwmMain? Main,
        int? Visibility,
        OwmWind? Wind,
        long? Dt,
        OwmSys? Sys,
        string? Name);

    private sealed record OwmCondition(string? Main, string? Description);

    private sealed record OwmMain(double? Temp, double? Pressure, double? Humidity);

    private sealed record OwmWind(double? Speed, double? Deg);

    private sealed record OwmSys(string? Country);
}
