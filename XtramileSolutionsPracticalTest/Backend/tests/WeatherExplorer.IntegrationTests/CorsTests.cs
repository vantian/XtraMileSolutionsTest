using System.Net;
using System.Net.Http.Json;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.IntegrationTests.Infrastructure;

namespace WeatherExplorer.IntegrationTests;

/// <summary>
/// FrontendCorsPolicy behavior as a browser would observe it: preflights for every documented origin (local Vite,
/// preview, Docker frontend, Firebase), simple requests, denied origins, CORS headers on error responses and
/// configuration overrides. A denied origin is not a 403 — the response simply lacks Access-Control-Allow-Origin.
/// </summary>
public sealed class CorsTests
{
    /// <summary>Every default origin from appsettings.json, as browsers send it.</summary>
    public static TheoryData<string> AllowedOrigins =>
    [
        "http://localhost:5173",
        "https://localhost:5173",
        "http://localhost:4173",
        "http://localhost:5000",
        "http://localhost:3000",
        "https://vantian-xtramile-demo.web.app",
        "https://vantian-xtramile-demo.firebaseapp.com",
    ];

    /// <summary>POST preflight (JSON body) is approved for each allowed origin with the documented policy.</summary>
    [Theory]
    [MemberData(nameof(AllowedOrigins))]
    public async Task Preflight_Post_AllowedOrigin_IsApproved(string origin)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.SendAsync(Preflight("/api/weather/notes", origin, "POST", "content-type"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(origin, Header(response, "Access-Control-Allow-Origin"));
        Assert.Contains("POST", Header(response, "Access-Control-Allow-Methods"), StringComparison.Ordinal);
        Assert.Contains("Content-Type", Header(response, "Access-Control-Allow-Headers"), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("3600", Header(response, "Access-Control-Max-Age"));
        Assert.Null(Header(response, "Access-Control-Allow-Credentials")); // credentials are never allowed
    }

    /// <summary>GET preflight is approved too (browsers send one when custom headers are present).</summary>
    [Fact]
    public async Task Preflight_Get_AllowedOrigin_IsApproved()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.SendAsync(Preflight("/api/countries", "http://localhost:5173", "GET", "accept"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("http://localhost:5173", Header(response, "Access-Control-Allow-Origin"));
        Assert.Contains("GET", Header(response, "Access-Control-Allow-Methods"), StringComparison.Ordinal);
    }

    /// <summary>Unknown origins, look-alike hosts and wrong schemes/ports get no CORS approval.</summary>
    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("https://vantian-xtramile-demo.web.app.evil.example")]
    [InlineData("http://vantian-xtramile-demo.web.app")]  // http instead of https
    [InlineData("http://localhost:5174")]                 // wrong port
    public async Task Preflight_DisallowedOrigin_IsNotApproved(string origin)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.SendAsync(Preflight("/api/weather/notes", origin, "POST", "content-type"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(Header(response, "Access-Control-Allow-Origin"));
    }

    /// <summary>
    /// Methods and headers outside the policy are not approved. ASP.NET Core answers the preflight with the configured
    /// lists only (GET,POST / Content-Type,Accept) and leaves enforcement to the browser, which then blocks the request
    /// because the requested method or header is missing from those lists.
    /// </summary>
    [Theory]
    [InlineData("DELETE", "content-type", "DELETE", null)]
    [InlineData("POST", "authorization", null, "authorization")]
    public async Task Preflight_UnlistedMethodOrHeader_IsNotApproved(string method, string headers, string? deniedMethod, string? deniedHeader)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.SendAsync(Preflight("/api/weather/notes", "http://localhost:5173", method, headers), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("GET,POST", Header(response, "Access-Control-Allow-Methods"));
        Assert.Equal("Content-Type,Accept", Header(response, "Access-Control-Allow-Headers"));
        if (deniedMethod is not null)
        {
            Assert.DoesNotContain(deniedMethod, Header(response, "Access-Control-Allow-Methods")!, StringComparison.OrdinalIgnoreCase);
        }

        if (deniedHeader is not null)
        {
            Assert.DoesNotContain(deniedHeader, Header(response, "Access-Control-Allow-Headers")!, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Actual requests: allowed origin is echoed (with Vary: Origin), denied origin still gets data but no CORS header.</summary>
    [Fact]
    public async Task SimpleGet_EchoesOnlyAllowedOrigin()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var allowed = await client.SendAsync(WithOrigin(HttpMethod.Get, "/api/countries", "https://vantian-xtramile-demo.web.app"), ct);
        using var denied = await client.SendAsync(WithOrigin(HttpMethod.Get, "/api/countries", "https://evil.example"), ct);

        // Assert
        Assert.Equal("https://vantian-xtramile-demo.web.app", Header(allowed, "Access-Control-Allow-Origin"));
        Assert.Contains("Origin", allowed.Headers.Vary);
        Assert.Equal(HttpStatusCode.OK, denied.StatusCode);
        Assert.Null(Header(denied, "Access-Control-Allow-Origin"));
    }

    /// <summary>The Location header of a 201 is exposed to browser scripts.</summary>
    [Fact]
    public async Task Created_ExposesLocationHeader()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();
        var request = WithOrigin(HttpMethod.Post, "/api/weather/notes", "http://localhost:3000");
        request.Content = JsonContent.Create(new { countryCode = "ID", cityName = "Bogor", note = "From Docker frontend" });

        // Act
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("http://localhost:3000", Header(response, "Access-Control-Allow-Origin"));
        Assert.Contains("Location", Header(response, "Access-Control-Expose-Headers"), StringComparison.Ordinal);
    }

    /// <summary>
    /// Error responses produced by the exception handler keep CORS headers; otherwise the browser would hide the
    /// ProblemDetails body and the frontend could not show validation or provider errors.
    /// </summary>
    [Theory]
    [InlineData("/api/countries/IDN/cities", HttpStatusCode.BadRequest)]
    [InlineData("/api/countries/ZZ/cities", HttpStatusCode.NotFound)]
    [InlineData("/api/weather/Bogor?countryCode=ID", HttpStatusCode.ServiceUnavailable)]
    public async Task ErrorResponses_KeepCorsHeaders(string url, HttpStatusCode expected)
    {
        // Arrange
        var failure = new UpstreamServiceException("Weather provider", UpstreamFailureKind.Unavailable, "Unavailable.");
        await using var factory = new WeatherApiFactory { WeatherOverride = new FakeWeatherService(null, failure) };
        using var client = factory.CreateClient();

        // Act
        using var response = await client.SendAsync(WithOrigin(HttpMethod.Get, url, "http://localhost:5173"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("http://localhost:5173", Header(response, "Access-Control-Allow-Origin"));
    }

    /// <summary>500s from unexpected exceptions keep CORS headers too.</summary>
    [Fact]
    public async Task UnexpectedError_KeepsCorsHeaders()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        factory.Countries.Failure = new InvalidOperationException("boom");
        using var client = factory.CreateClient();

        // Act
        using var response = await client.SendAsync(
            WithOrigin(HttpMethod.Get, "/api/countries", "https://vantian-xtramile-demo.firebaseapp.com"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("https://vantian-xtramile-demo.firebaseapp.com", Header(response, "Access-Control-Allow-Origin"));
    }

    /// <summary>
    /// Configuration override (as with <c>Cors__AllowedOrigins__0</c>): the new origin is allowed after normalization
    /// (trailing slash, case), and the default it replaced at index 0 is no longer allowed.
    /// </summary>
    [Fact]
    public async Task ConfigurationOverride_ReplacesOriginByIndex()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        factory.Settings["Cors:AllowedOrigins:0"] = "HTTPS://Staging.Example.com/";
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var overridden = await client.SendAsync(Preflight("/api/countries", "https://staging.example.com", "GET", "accept"), ct);
        using var replaced = await client.SendAsync(Preflight("/api/countries", "http://localhost:5173", "GET", "accept"), ct);
        using var untouched = await client.SendAsync(Preflight("/api/countries", "http://localhost:3000", "GET", "accept"), ct);

        // Assert
        Assert.Equal("https://staging.example.com", Header(overridden, "Access-Control-Allow-Origin"));
        Assert.Null(Header(replaced, "Access-Control-Allow-Origin"));
        Assert.Equal("http://localhost:3000", Header(untouched, "Access-Control-Allow-Origin"));
    }

    private static HttpRequestMessage Preflight(string url, string origin, string method, string headers)
    {
        var request = WithOrigin(HttpMethod.Options, url, origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", headers);
        return request;
    }

    private static HttpRequestMessage WithOrigin(HttpMethod method, string url, string origin)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Origin", origin);
        return request;
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;
}
