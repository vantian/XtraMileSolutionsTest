using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Application.Modules.Countries.Dtos;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Application.Modules.Weather.Services;

namespace WeatherExplorer.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API (Program.cs, middleware, Mediator, validation, EF Core) in-process for offline integration tests.
/// <list type="bullet">
/// <item>Each factory gets a uniquely named SQLite in-memory database, so tests never share data.</item>
/// <item><see cref="Countries"/> replaces the CountriesNow adapter unless <see cref="UseRealCountryAdapter"/> is set.</item>
/// <item><see cref="WeatherOverride"/> replaces the weather adapter; when null, the real OpenWeatherMap adapter runs against <see cref="ProviderHttp"/>.</item>
/// <item>The primary handler of <b>every</b> HttpClient is <see cref="ProviderHttp"/>, which by default refuses requests:
/// no test can reach the internet, even by mistake.</item>
/// </list>
/// </summary>
public sealed class WeatherApiFactory : WebApplicationFactory<Program>
{
    /// <summary>API key configured for the real weather adapter; asserted in outgoing requests.</summary>
    public const string TestApiKey = "integration-test-key";

    /// <summary>Fake location provider (Indonesia: Bogor, Jakarta; United States: Boston).</summary>
    public FakeCountryService Countries { get; } = new();

    /// <summary>Optional weather provider replacement; null keeps the real adapter wired to <see cref="ProviderHttp"/>.</summary>
    public IWeatherService? WeatherOverride { get; init; }

    /// <summary>Keeps the real CountriesNow adapter (wired to <see cref="ProviderHttp"/>) instead of <see cref="Countries"/>.</summary>
    public bool UseRealCountryAdapter { get; init; }

    /// <summary>Configuration overrides applied on top of appsettings, e.g. CORS origins.</summary>
    public Dictionary<string, string?> Settings { get; } = new();

    /// <summary>The only "network" available to the API under test.</summary>
    public ProviderHttpHandler ProviderHttp { get; } = new();

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Database:ConnectionString"] = $"Data Source=it-{Guid.NewGuid():N};Mode=Memory;Cache=Shared",
                ["OpenWeatherMap:BaseUrl"] = "https://weather.invalid/",
                ["OpenWeatherMap:ApiKey"] = TestApiKey,
                ["Countries:BaseUrl"] = "https://countries.invalid/",
            };
            foreach (var (key, value) in Settings)
            {
                settings[key] = value;
            }

            configuration.AddInMemoryCollection(settings);
        });

        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureTestServices(services =>
        {
            services.ConfigureHttpClientDefaults(http =>
                http.ConfigurePrimaryHttpMessageHandler(() => new ForwardingHandler(ProviderHttp)));

            if (!UseRealCountryAdapter)
            {
                services.RemoveAll<ICountryService>();
                services.AddSingleton<ICountryService>(Countries);
            }

            if (WeatherOverride is not null)
            {
                services.RemoveAll<IWeatherService>();
                services.AddSingleton(WeatherOverride);
            }
        });
    }

    /// <summary>Per-client wrapper so the HttpClientFactory can dispose handlers without disposing the shared recorder.</summary>
    private sealed class ForwardingHandler(ProviderHttpHandler target) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            target.HandleAsync(request, cancellationToken);
    }
}

/// <summary>
/// Stand-in for the internet. Records every outbound request and answers with <see cref="Responder"/>;
/// without a responder it throws, so an unplanned provider call fails loudly instead of going online.
/// </summary>
public sealed class ProviderHttpHandler
{
    private readonly ConcurrentQueue<HttpRequestMessage> _requests = new();

    /// <summary>Produces the fake provider response; null means "network blocked".</summary>
    public Func<HttpRequestMessage, HttpResponseMessage>? Responder { get; set; }

    /// <summary>Requests the API attempted to send.</summary>
    public IReadOnlyCollection<HttpRequestMessage> Requests => _requests;

    /// <summary>Records and answers one request.</summary>
    internal Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Enqueue(request);
        return Responder is { } responder
            ? Task.FromResult(responder(request))
            : Task.FromException<HttpResponseMessage>(new HttpRequestException("Outbound network access is blocked in integration tests."));
    }
}

/// <summary>
/// In-memory location provider with a fixed data set. <see cref="Failure"/> makes every call throw,
/// to exercise provider-failure status mapping end to end.
/// </summary>
public sealed class FakeCountryService : ICountryService
{
    private readonly Dictionary<string, string[]> _cities = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ID"] = ["Bogor", "Jakarta"],
        ["US"] = ["Boston"],
    };

    /// <summary>When set, every call throws this exception.</summary>
    public Exception? Failure { get; set; }

    /// <inheritdoc />
    public Task<IReadOnlyList<CountryDto>> GetCountriesAsync(CancellationToken cancellationToken) =>
        Failure is not null
            ? Task.FromException<IReadOnlyList<CountryDto>>(Failure)
            : Task.FromResult<IReadOnlyList<CountryDto>>([new("US", "United States"), new("ID", "Indonesia")]);

    /// <inheritdoc />
    public Task<IReadOnlyList<string>?> GetCitiesAsync(string countryCode, CancellationToken cancellationToken) =>
        Failure is not null
            ? Task.FromException<IReadOnlyList<string>?>(Failure)
            : Task.FromResult<IReadOnlyList<string>?>(_cities.TryGetValue(countryCode, out var cities) ? cities : null);
}

/// <summary>
/// Weather provider fake returning a fixed observation (or null / an exception), for endpoint-level status tests
/// that should not depend on the OpenWeatherMap wire format.
/// </summary>
/// <param name="observation">Observation to return; null simulates an unknown location.</param>
/// <param name="failure">Exception to throw instead, e.g. an <see cref="UpstreamServiceException"/>.</param>
public sealed class FakeWeatherService(WeatherObservation? observation, Exception? failure = null) : IWeatherService
{
    /// <summary>A complete daytime observation for Bogor in imperial units (77 °F, 10 mph from 200°, 50 % humidity).</summary>
    public static WeatherObservation Bogor { get; } = new(
        "Bogor", "ID", new DateTime(2026, 12, 10, 5, 0, 0, DateTimeKind.Utc),
        TemperatureFahrenheit: 77, FeelsLikeFahrenheit: 80, WindSpeedMph: 10, WindDirectionDegrees: 200, VisibilityMeters: 10000,
        PressureHpa: 1012, RelativeHumidityPercent: 50, SkyCondition: "Clouds", Description: "Broken clouds",
        SunriseUtc: new DateTime(2026, 12, 9, 23, 0, 0, DateTimeKind.Utc), SunsetUtc: new DateTime(2026, 12, 10, 11, 0, 0, DateTimeKind.Utc));

    /// <inheritdoc />
    public Task<WeatherObservation?> GetCurrentWeatherAsync(string cityName, string countryCode, CancellationToken cancellationToken) =>
        failure is not null ? Task.FromException<WeatherObservation?>(failure) : Task.FromResult(observation);
}
