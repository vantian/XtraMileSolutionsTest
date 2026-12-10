using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Infrastructure.Options;
using WeatherExplorer.Api.Infrastructure.Services;

namespace WeatherExplorer.UnitTests.Infrastructure;

/// <summary>
/// OpenWeatherMap adapter against a fake HTTP handler: request construction (imperial units, encoding, key),
/// response mapping, not-found handling, malformed payloads, failure classification and key secrecy.
/// </summary>
public sealed class OpenWeatherMapWeatherServiceTests
{
    private const string ApiKey = "test-secret-key";

    /// <summary>Documented Current Weather response shape (imperial units).</summary>
    private const string ValidPayload = """
        {
          "coord":{"lon":106.79,"lat":-6.59},
          "weather":[{"id":803,"main":"Clouds","description":"broken clouds","icon":"04d"}],
          "main":{"temp":77,"feels_like":80,"temp_min":75,"temp_max":79,"pressure":1012,"humidity":50},
          "visibility":10000,
          "wind":{"speed":10,"deg":200},
          "dt":1765342800,
          "sys":{"country":"ID","sunrise":1765320000,"sunset":1765364400},
          "name":"Bogor",
          "cod":200
        }
        """;

    private static OpenWeatherMapWeatherService CreateService(FakeHttpMessageHandler handler, string apiKey = ApiKey) => new(
        handler.CreateClient("https://weather.test/"),
        Microsoft.Extensions.Options.Options.Create(new OpenWeatherMapOptions { BaseUrl = new Uri("https://weather.test/"), ApiKey = apiKey }),
        NullLogger<OpenWeatherMapWeatherService>.Instance);

    /// <summary>The request asks for imperial units, escapes user input per component and sends the key.</summary>
    [Fact]
    public async Task Request_UsesImperialUnitsAndEscapesInput()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(ValidPayload);
        var service = CreateService(handler);

        // Act
        await service.GetCurrentWeatherAsync("São Paulo & Co", "BR", TestContext.Current.CancellationToken);

        // Assert
        var uri = handler.Requests.Single().RequestUri!;
        Assert.Equal("/data/2.5/weather", uri.AbsolutePath);
        Assert.Contains("q=S%C3%A3o%20Paulo%20%26%20Co,BR", uri.Query, StringComparison.Ordinal);
        Assert.Contains("units=imperial", uri.Query, StringComparison.Ordinal);
        Assert.Contains($"appid={ApiKey}", uri.Query, StringComparison.Ordinal);
    }

    /// <summary>Every field the API needs is mapped from the wire format; Unix times become UTC.</summary>
    [Fact]
    public async Task Response_MapsAllFields()
    {
        // Arrange
        var service = CreateService(FakeHttpMessageHandler.Json(ValidPayload));

        // Act
        var observation = await service.GetCurrentWeatherAsync("Bogor", "ID", TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(observation);
        Assert.Equal("Bogor", observation.CityName);
        Assert.Equal("ID", observation.CountryCode);
        Assert.Equal(new DateTime(2025, 12, 10, 5, 0, 0, DateTimeKind.Utc), observation.ObservedAtUtc);
        Assert.Equal(DateTimeKind.Utc, observation.ObservedAtUtc.Kind);
        Assert.Equal(77d, observation.TemperatureFahrenheit);
        Assert.Equal(80d, observation.FeelsLikeFahrenheit);
        Assert.Equal(10d, observation.WindSpeedMph);
        Assert.Equal(200d, observation.WindDirectionDegrees);
        Assert.Equal(10000, observation.VisibilityMeters);
        Assert.Equal(1012d, observation.PressureHpa);
        Assert.Equal(50d, observation.RelativeHumidityPercent);
        Assert.Equal("Clouds", observation.SkyCondition);
        Assert.Equal("Broken clouds", observation.Description);
        Assert.Equal(new DateTime(2025, 12, 9, 22, 40, 0, DateTimeKind.Utc), observation.SunriseUtc);
        Assert.Equal(new DateTime(2025, 12, 10, 11, 0, 0, DateTimeKind.Utc), observation.SunsetUtc);
    }

    /// <summary>Optional blocks may be absent; they map to null rather than fabricated values.</summary>
    [Fact]
    public async Task Response_MissingOptionalValues_MapToNull()
    {
        // Arrange
        const string minimal = """
            {"weather":[{"main":"Clear"}],"main":{"temp":50,"pressure":1000},"wind":{"speed":0},"dt":1765342800}
            """;
        var service = CreateService(FakeHttpMessageHandler.Json(minimal));

        // Act
        var observation = await service.GetCurrentWeatherAsync("Bogor", "ID", TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(observation);
        Assert.Null(observation.FeelsLikeFahrenheit);
        Assert.Null(observation.RelativeHumidityPercent);
        Assert.Null(observation.VisibilityMeters);
        Assert.Null(observation.WindDirectionDegrees);
        Assert.Null(observation.SunriseUtc);
        Assert.Equal("Clear", observation.Description); // falls back to the condition group
    }

    /// <summary>404 ("city not found") and 400 ("nothing to geocode") mean an unknown location → null → API 404.</summary>
    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task UnknownLocation_ReturnsNull(HttpStatusCode status)
    {
        // Arrange
        var service = CreateService(FakeHttpMessageHandler.Json("""{"cod":"404","message":"city not found"}""", status));

        // Act
        var observation = await service.GetCurrentWeatherAsync("Atlantis", "ID", TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(observation);
    }

    /// <summary>Failure classification (→ 502/503/504); messages never contain the key or the request URL.</summary>
    [Theory]
    [MemberData(nameof(FailureCases))]
    public async Task Failures_AreClassifiedWithoutLeakingSecrets(Func<FakeHttpMessageHandler> handlerFactory, UpstreamFailureKind expectedKind)
    {
        // Arrange
        var service = CreateService(handlerFactory());

        // Act
        var exception = await Assert.ThrowsAsync<UpstreamServiceException>(
            () => service.GetCurrentWeatherAsync("Bogor", "ID", TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(expectedKind, exception.Kind);
        Assert.DoesNotContain(ApiKey, exception.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("weather.test", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>HTTP errors, malformed or implausible payloads, transport failures and timeouts.</summary>
    public static TheoryData<Func<FakeHttpMessageHandler>, UpstreamFailureKind> FailureCases => new()
    {
        { () => FakeHttpMessageHandler.Json("""{"cod":401}""", HttpStatusCode.Unauthorized), UpstreamFailureKind.Unavailable },
        { () => FakeHttpMessageHandler.Json("""{"cod":429}""", HttpStatusCode.TooManyRequests), UpstreamFailureKind.Unavailable },
        { () => FakeHttpMessageHandler.Json("{}", HttpStatusCode.BadGateway), UpstreamFailureKind.Unavailable },
        { () => FakeHttpMessageHandler.Json("not json"), UpstreamFailureKind.InvalidResponse },
        { () => FakeHttpMessageHandler.Json("""{"weather":[],"main":{"temp":50,"pressure":1000},"wind":{"speed":1},"dt":1}"""), UpstreamFailureKind.InvalidResponse },
        { () => FakeHttpMessageHandler.Json("""{"weather":[{"main":"Clear"}],"wind":{"speed":1},"dt":1}"""), UpstreamFailureKind.InvalidResponse },
        { () => FakeHttpMessageHandler.Json("""{"weather":[{"main":"Clear"}],"main":{"temp":-500,"pressure":1000},"wind":{"speed":1},"dt":1}"""), UpstreamFailureKind.InvalidResponse },
        { () => FakeHttpMessageHandler.Json("""{"weather":[{"main":"Clear"}],"main":{"temp":50,"pressure":1000},"wind":{"speed":-3},"dt":1}"""), UpstreamFailureKind.InvalidResponse },
        { () => FakeHttpMessageHandler.Throws(new HttpRequestException("connection refused")), UpstreamFailureKind.Unavailable },
        { () => FakeHttpMessageHandler.Throws(new TaskCanceledException("timeout", new TimeoutException())), UpstreamFailureKind.Timeout },
        { () => FakeHttpMessageHandler.Throws(new Polly.Timeout.TimeoutRejectedException()), UpstreamFailureKind.Timeout },
    };

    /// <summary>A missing or placeholder key fails fast as "unavailable" without sending any request.</summary>
    [Theory]
    [InlineData("")]
    [InlineData(OpenWeatherMapOptions.PlaceholderApiKey)]
    public async Task MissingApiKey_FailsWithoutCallingProvider(string apiKey)
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(ValidPayload);
        var service = CreateService(handler, apiKey);

        // Act
        var exception = await Assert.ThrowsAsync<UpstreamServiceException>(
            () => service.GetCurrentWeatherAsync("Bogor", "ID", TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(UpstreamFailureKind.Unavailable, exception.Kind);
        Assert.Empty(handler.Requests);
    }
}
