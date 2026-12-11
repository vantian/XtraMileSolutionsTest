using Microsoft.Extensions.Caching.Memory;
using NSubstitute;
using XtrailePraticalTest.Application.Features.Country.Queries;
using XtrailePraticalTest.Application.Interfaces;
using XtrailePraticalTest.Domain.Entities;

namespace XtrailePraticalTest.Tests.Application;

public sealed class GetCitiesByCountryQueryHandlerTests : IDisposable {

    private readonly ICountryRepository _countryRepository = Substitute.For<ICountryRepository>();

    private readonly MemoryCache _memoryCache = new(new MemoryCacheOptions());

    private readonly GetCitiesByCountryQueryHandler _handler;

    public GetCitiesByCountryQueryHandlerTests() {
        _handler = new GetCitiesByCountryQueryHandler(_countryRepository, _memoryCache);
    }

    [Fact]
    public async Task Handle_UnknownCountry_ReturnsNotFound() {
        _countryRepository.GetByThreeCodeAsync("XYZ", Arg.Any<CancellationToken>()).Returns((Country?)null);

        var result = await _handler.Handle(new GetCitiesByCountryQuery("xyz"), TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task Handle_KnownCountry_ReturnsItsCities() {
        SetUpIndonesiaWithCities("Bandung", "Jakarta");

        var result = await _handler.Handle(new GetCitiesByCountryQuery("idn"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(["Bandung", "Jakarta"], result.Data!.Select(c => c.Name));
    }

    [Fact]
    public async Task Handle_SameCountryTwice_ReadsRepositoryOnce() {
        var country = SetUpIndonesiaWithCities("Jakarta");

        await _handler.Handle(new GetCitiesByCountryQuery("IDN"), TestContext.Current.CancellationToken);
        var secondResult = await _handler.Handle(new GetCitiesByCountryQuery("idn"), TestContext.Current.CancellationToken);

        Assert.Equal(["Jakarta"], secondResult.Data!.Select(c => c.Name));
        await _countryRepository.Received(1).GetCitiesAsync(country.Id, Arg.Any<CancellationToken>());
    }

    public void Dispose() => _memoryCache.Dispose();

    private Country SetUpIndonesiaWithCities(params string[] cityNames) {
        var country = Country.Create("IDN", "Indonesia");
        _countryRepository.GetByThreeCodeAsync("IDN", Arg.Any<CancellationToken>()).Returns(country);
        _countryRepository.GetCitiesAsync(country.Id, Arg.Any<CancellationToken>())
            .Returns(cityNames.Select(name => City.Create(Guid.NewGuid(), name)).ToList());

        return country;
    }
}
