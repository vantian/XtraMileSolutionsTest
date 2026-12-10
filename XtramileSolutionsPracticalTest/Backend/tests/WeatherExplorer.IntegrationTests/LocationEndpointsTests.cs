using System.Net;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.IntegrationTests.Infrastructure;

namespace WeatherExplorer.IntegrationTests;

/// <summary>
/// <c>GET /api/countries</c> and <c>GET /api/countries/{countryCode}/cities</c> through the full pipeline:
/// routing → Mediator → validation behavior → handler → JSON / ProblemDetails.
/// </summary>
public sealed class LocationEndpointsTests
{
    /// <summary>Countries are returned with the documented contract, sorted by name.</summary>
    [Fact]
    public async Task GetCountries_ReturnsSortedContract()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/countries", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ProblemAssert.JsonAsync(response);
        Assert.Equal(
            ["ID:Indonesia", "US:United States"],
            body.EnumerateArray().Select(c => $"{c.GetProperty("code").GetString()}:{c.GetProperty("name").GetString()}"));
    }

    /// <summary>Lowercase route codes are normalized; cities carry the country code.</summary>
    [Fact]
    public async Task GetCities_KnownCountry_ReturnsCities()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/countries/id/cities", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ProblemAssert.JsonAsync(response);
        Assert.Equal(["Bogor", "Jakarta"], body.EnumerateArray().Select(c => c.GetProperty("name").GetString()));
        Assert.All(body.EnumerateArray(), c => Assert.Equal("ID", c.GetProperty("countryCode").GetString()));
    }

    /// <summary>Malformed codes fail validation with a camelCase field key.</summary>
    [Theory]
    [InlineData("IDN")]
    [InlineData("1D")]
    [InlineData("I")]
    public async Task GetCities_InvalidCode_Returns400(string code)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync($"/api/countries/{code}/cities", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsValidationProblemAsync(response, "countryCode");
    }

    /// <summary>A well-formed but unknown country is 404.</summary>
    [Fact]
    public async Task GetCities_UnknownCountry_Returns404()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/countries/ZZ/cities", TestContext.Current.CancellationToken);

        // Assert
        var body = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.NotFound);
        Assert.Equal("Country 'ZZ' was not found.", body.GetProperty("detail").GetString());
    }

    /// <summary>Provider failures map to 502/503/504 with the client-safe message only.</summary>
    [Theory]
    [InlineData(UpstreamFailureKind.InvalidResponse, HttpStatusCode.BadGateway)]
    [InlineData(UpstreamFailureKind.Unavailable, HttpStatusCode.ServiceUnavailable)]
    [InlineData(UpstreamFailureKind.Timeout, HttpStatusCode.GatewayTimeout)]
    public async Task ProviderFailure_MapsToGatewayStatus(UpstreamFailureKind kind, HttpStatusCode expected)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        factory.Countries.Failure = new UpstreamServiceException(
            "Country provider", kind, "Country provider failed.", new InvalidOperationException("internal detail https://secret.invalid"));
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/countries", TestContext.Current.CancellationToken);

        // Assert
        var body = await ProblemAssert.IsProblemAsync(response, expected);
        Assert.Equal("Country provider failed.", body.GetProperty("detail").GetString());
        Assert.DoesNotContain("secret.invalid", body.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Unexpected exceptions become a generic 500 that reveals nothing about the cause.</summary>
    [Fact]
    public async Task UnexpectedException_Returns500WithoutDetails()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        factory.Countries.Failure = new InvalidOperationException("connection string Password=hunter2");
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/api/countries", TestContext.Current.CancellationToken);

        // Assert
        var body = await ProblemAssert.IsProblemAsync(response, HttpStatusCode.InternalServerError);
        Assert.DoesNotContain("hunter2", body.ToString(), StringComparison.Ordinal);
    }
}
