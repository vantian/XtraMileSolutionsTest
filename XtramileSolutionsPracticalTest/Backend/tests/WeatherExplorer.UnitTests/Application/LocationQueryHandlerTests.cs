using NSubstitute;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Application.Modules.Cities.Queries;
using WeatherExplorer.Api.Application.Modules.Countries.Dtos;
using WeatherExplorer.Api.Application.Modules.Countries.Queries;
using WeatherExplorer.Api.Application.Modules.Countries.Services;

namespace WeatherExplorer.UnitTests.Application;

/// <summary>
/// Assessment §4: query handlers tested in isolation with mocked dependencies — countries and cities.
/// </summary>
public sealed class LocationQueryHandlerTests
{
    private readonly ICountryService _countryService = Substitute.For<ICountryService>();

    /// <summary>Provider noise (lowercase codes, duplicates, blanks, invalid codes) is cleaned and sorted by name.</summary>
    [Fact]
    public async Task GetCountries_RawProviderData_ReturnsCleanSortedList()
    {
        // Arrange
        _countryService.GetCountriesAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<CountryDto>>(
        [
            new("us", " United States "),
            new("ID", "Indonesia"),
            new("ID", "Indonesia (duplicate)"),
            new("XXX", "Invalid code"),
            new("FR", "  "),
            new("AU", "Australia"),
        ]));
        var handler = new GetCountriesQueryHandler(_countryService);

        // Act
        var result = await handler.Handle(new GetCountriesQuery(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [new CountryDto("AU", "Australia"), new CountryDto("ID", "Indonesia"), new CountryDto("US", "United States")],
            result);
    }

    /// <summary>The route code is normalized before the provider call, and cities are trimmed, de-duplicated and sorted.</summary>
    [Fact]
    public async Task GetCities_KnownCountry_NormalizesCodeAndCities()
    {
        // Arrange
        _countryService.GetCitiesAsync("ID", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<string>?>(["Jakarta", " bogor", "Bogor", "", "Bandung"]));
        var handler = new GetCitiesQueryHandler(_countryService);

        // Act
        var result = await handler.Handle(new GetCitiesQuery(" id "), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["Bandung", "bogor", "Jakarta"], result.Select(c => c.Name));
        Assert.All(result, c => Assert.Equal("ID", c.CountryCode));
    }

    /// <summary>A country unknown to the provider maps to <see cref="NotFoundException"/> (HTTP 404).</summary>
    [Fact]
    public async Task GetCities_UnknownCountry_ThrowsNotFound()
    {
        // Arrange
        _countryService.GetCitiesAsync("ZZ", Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<string>?>(null));
        var handler = new GetCitiesQueryHandler(_countryService);

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetCitiesQuery("ZZ"), TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.Equal("Country", exception.ResourceName);
    }

    /// <summary>A valid country with no cities is an empty list, not an error.</summary>
    [Fact]
    public async Task GetCities_CountryWithoutCities_ReturnsEmpty()
    {
        // Arrange
        _countryService.GetCitiesAsync("VA", Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<string>?>([]));
        var handler = new GetCitiesQueryHandler(_countryService);

        // Act
        var result = await handler.Handle(new GetCitiesQuery("VA"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result);
    }

    /// <summary>The handler passes the request's cancellation token through to the provider.</summary>
    [Fact]
    public async Task GetCountries_PropagatesCancellationToken()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        _countryService.GetCountriesAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<CountryDto>>([]));
        var handler = new GetCountriesQueryHandler(_countryService);

        // Act
        await handler.Handle(new GetCountriesQuery(), cts.Token);

        // Assert
        await _countryService.Received(1).GetCountriesAsync(cts.Token);
    }
}
