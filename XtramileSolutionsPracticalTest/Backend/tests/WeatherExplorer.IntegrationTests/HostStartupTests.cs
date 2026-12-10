using System.Net;
using Microsoft.Extensions.Options;
using WeatherExplorer.IntegrationTests.Infrastructure;

namespace WeatherExplorer.IntegrationTests;

/// <summary>
/// Host-level behavior: startup, health, routing fallbacks, the offline guarantee and fail-fast configuration validation.
/// </summary>
public sealed class HostStartupTests
{
    /// <summary>/health is a liveness probe: 200 "Healthy" without touching any provider.</summary>
    [Fact]
    public async Task Health_ReturnsHealthyWithoutProviderCalls()
    {
        // Arrange
        await using var factory = new WeatherApiFactory { UseRealCountryAdapter = true };
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Empty(factory.ProviderHttp.Requests);
    }

    /// <summary>Unmatched routes and methods return ProblemDetails, not empty bodies.</summary>
    [Theory]
    [InlineData("GET", "/__does-not-exist", HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/weather/notes/not-a-guid", HttpStatusCode.NotFound)]
    [InlineData("DELETE", "/api/countries", HttpStatusCode.MethodNotAllowed)]
    public async Task UnmatchedRequests_ReturnProblemDetails(string method, string path, HttpStatusCode expected)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsProblemAsync(response, expected);
    }

    /// <summary>
    /// Offline guarantee: with the real CountriesNow adapter in place, its request is intercepted by the test handler
    /// (never sent to the internet) and surfaces as 503. The adapter's resilience pipeline retries once.
    /// </summary>
    [Fact]
    public async Task RealProviderCall_IsInterceptedAndMappedTo503()
    {
        // Arrange
        await using var factory = new WeatherApiFactory { UseRealCountryAdapter = true };
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/countries", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsProblemAsync(response, HttpStatusCode.ServiceUnavailable);
        Assert.NotEmpty(factory.ProviderHttp.Requests);
        Assert.All(factory.ProviderHttp.Requests, r => Assert.Equal("countries.invalid", r.RequestUri!.Host));
    }

    /// <summary>
    /// Invalid configuration stops the host at startup (ValidateOnStart) rather than failing on first use.
    /// When several option sets fail together (e.g. a zero timeout also invalidates the derived resilience options),
    /// the host reports them as an <see cref="AggregateException"/> of validation failures.
    /// </summary>
    [Theory]
    [InlineData("Cors:AllowedOrigins:0", "*")]
    [InlineData("Cors:AllowedOrigins:0", "https://example.com/path")]
    [InlineData("OpenWeatherMap:TimeoutSeconds", "0")]
    [InlineData("Database:ConnectionString", "")]
    public async Task InvalidConfiguration_FailsStartup(string key, string value)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        factory.Settings[key] = value;

        // Act
        var exception = Record.Exception(() => factory.CreateClient());

        // Assert
        Assert.NotNull(exception);
        var failures = exception is AggregateException aggregate ? aggregate.Flatten().InnerExceptions : [exception];
        Assert.NotEmpty(failures);
        Assert.All(failures, f => Assert.IsType<OptionsValidationException>(f));
    }
}
