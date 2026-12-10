using System.Net;
using System.Text;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.IntegrationTests.Infrastructure;

namespace WeatherExplorer.IntegrationTests;

/// <summary>
/// <c>GET /api/weather/{cityName}?countryCode=</c>. The success test runs the <b>real</b> OpenWeatherMap adapter
/// (typed client, resilience pipeline, JSON mapping) against a fake HTTP response, covering the full path from
/// imperial provider payload to the metric API contract.
/// </summary>
public sealed class WeatherEndpointsTests
{
    private const string OpenWeatherMapPayload = """
        {
          "weather":[{"id":803,"main":"Clouds","description":"broken clouds","icon":"04d"}],
          "main":{"temp":77,"feels_like":80,"pressure":1012,"humidity":50},
          "visibility":10000,
          "wind":{"speed":10,"deg":200},
          "dt":1796878800,
          "sys":{"country":"ID","sunrise":1796857200,"sunset":1796900400},
          "name":"Bogor"
        }
        """;

    /// <summary>All assessment payload fields are returned, converted to metric, from an imperial provider response.</summary>
    [Fact]
    public async Task GetWeather_RealAdapter_ReturnsAllMetrics()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        factory.ProviderHttp.Responder = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(OpenWeatherMapPayload, Encoding.UTF8, "application/json"),
        };
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/weather/Bogor?countryCode=id", TestContext.Current.CancellationToken);

        // Assert: provider request used imperial units, the encoded location and the configured key
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = Assert.Single(factory.ProviderHttp.Requests);
        Assert.Equal("weather.invalid", request.RequestUri!.Host);
        Assert.Contains("q=Bogor,ID", request.RequestUri.Query, StringComparison.Ordinal);
        Assert.Contains("units=imperial", request.RequestUri.Query, StringComparison.Ordinal);
        Assert.Contains($"appid={WeatherApiFactory.TestApiKey}", request.RequestUri.Query, StringComparison.Ordinal);

        // Assert: location, UTC time, both temperatures, wind, visibility, pressure, sky, humidity and dew point
        var body = await ProblemAssert.JsonAsync(response);
        Assert.Equal("Bogor", body.GetProperty("cityName").GetString());
        Assert.Equal("ID", body.GetProperty("countryCode").GetString());
        Assert.Equal("Indonesia", body.GetProperty("countryName").GetString());
        Assert.Equal("2026-12-10T05:00:00Z", body.GetProperty("observedAtUtc").GetString());
        Assert.Equal(77, body.GetProperty("temperatureFahrenheit").GetDouble());
        Assert.Equal(25, body.GetProperty("temperatureCelsius").GetDouble());
        Assert.Equal(26.67, body.GetProperty("feelsLikeCelsius").GetDouble());
        Assert.Equal(16.09, body.GetProperty("windSpeedKmh").GetDouble());
        Assert.Equal(200, body.GetProperty("windDirectionDegrees").GetDouble());
        Assert.Equal("SSW", body.GetProperty("windDirection").GetString());
        Assert.Equal(10000, body.GetProperty("visibilityMeters").GetInt32());
        Assert.Equal(1012, body.GetProperty("pressureHpa").GetDouble());
        Assert.Equal("Clouds", body.GetProperty("skyCondition").GetString());
        Assert.Equal("Broken clouds", body.GetProperty("description").GetString());
        Assert.Equal(50, body.GetProperty("relativeHumidity").GetDouble());
        Assert.Equal(13.85, body.GetProperty("dewPointCelsius").GetDouble());
        Assert.True(body.GetProperty("dewPointIsEstimated").GetBoolean());
        Assert.True(body.GetProperty("isDaytime").GetBoolean());
    }

    /// <summary>The provider's "city not found" becomes a 404 for the client.</summary>
    [Fact]
    public async Task GetWeather_ProviderCityNotFound_Returns404()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        factory.ProviderHttp.Responder = _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent("""{"cod":"404","message":"city not found"}""", Encoding.UTF8, "application/json"),
        };
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/weather/Atlantis?countryCode=ID", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsProblemAsync(response, HttpStatusCode.NotFound);
    }

    /// <summary>With the committed placeholder key, the API answers 503 and never contacts the provider.</summary>
    [Fact]
    public async Task GetWeather_PlaceholderKey_Returns503WithoutProviderCall()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        factory.Settings["OpenWeatherMap:ApiKey"] = "YOUR_API_KEY";
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/weather/Bogor?countryCode=ID", TestContext.Current.CancellationToken);

        // Assert
        var body = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.ServiceUnavailable);
        Assert.Equal("Weather provider is not configured.", body.GetProperty("detail").GetString());
        Assert.Empty(factory.ProviderHttp.Requests);
    }

    /// <summary>Input validation: countryCode is required and must be alpha-2; city must be non-blank.</summary>
    [Theory]
    [InlineData("/api/weather/Bogor", "countryCode")]
    [InlineData("/api/weather/Bogor?countryCode=IDN", "countryCode")]
    [InlineData("/api/weather/%20?countryCode=ID", "cityName")]
    public async Task GetWeather_InvalidInput_Returns400(string url, string field)
    {
        // Arrange
        await using var factory = new WeatherApiFactory { WeatherOverride = new FakeWeatherService(FakeWeatherService.Bogor) };
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsValidationProblemAsync(response, field);
    }

    /// <summary>A valid but unknown country is 404 before any weather lookup.</summary>
    [Fact]
    public async Task GetWeather_UnknownCountry_Returns404()
    {
        // Arrange
        await using var factory = new WeatherApiFactory { WeatherOverride = new FakeWeatherService(FakeWeatherService.Bogor) };
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/weather/Paris?countryCode=FR", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsProblemAsync(response, HttpStatusCode.NotFound);
    }

    /// <summary>Weather provider failures map to 502/503/504.</summary>
    [Theory]
    [InlineData(UpstreamFailureKind.InvalidResponse, HttpStatusCode.BadGateway)]
    [InlineData(UpstreamFailureKind.Unavailable, HttpStatusCode.ServiceUnavailable)]
    [InlineData(UpstreamFailureKind.Timeout, HttpStatusCode.GatewayTimeout)]
    public async Task GetWeather_ProviderFailure_MapsToGatewayStatus(UpstreamFailureKind kind, HttpStatusCode expected)
    {
        // Arrange
        var failure = new UpstreamServiceException("Weather provider", kind, "Weather provider failed.");
        await using var factory = new WeatherApiFactory { WeatherOverride = new FakeWeatherService(null, failure) };
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/weather/Bogor?countryCode=ID", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsProblemAsync(response, expected);
    }
}
