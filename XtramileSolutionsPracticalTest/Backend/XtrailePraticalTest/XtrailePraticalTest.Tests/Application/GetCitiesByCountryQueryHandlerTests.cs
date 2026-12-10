using NSubstitute;
using XtrailePraticalTest.Application.Features.Country.Queries;
using XtrailePraticalTest.Application.Interfaces;
using XtrailePraticalTest.Domain.Entities;

namespace XtrailePraticalTest.Tests.Application;

public sealed class GetCitiesByCountryQueryHandlerTests {

    private readonly ICountryRepository _countryRepository = Substitute.For<ICountryRepository>();

    [Fact]
    public async Task Handle_UnknownCountry_ReturnsNotFound() {
        _countryRepository.GetByThreeCodeAsync("XYZ", Arg.Any<CancellationToken>()).Returns((Country?)null);
        var handler = new GetCitiesByCountryQueryHandler(_countryRepository);

        var result = await handler.Handle(new GetCitiesByCountryQuery("xyz"), TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task Handle_KnownCountry_ReturnsItsCities() {
        var country = Country.Create("IDN", "Indonesia");
        _countryRepository.GetByThreeCodeAsync("IDN", Arg.Any<CancellationToken>()).Returns(country);
        _countryRepository.GetCitiesAsync(country.Id, Arg.Any<CancellationToken>())
            .Returns([City.Create(Guid.NewGuid(), "Bandung"), City.Create(Guid.NewGuid(), "Jakarta")]);
        var handler = new GetCitiesByCountryQueryHandler(_countryRepository);

        var result = await handler.Handle(new GetCitiesByCountryQuery("idn"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(["Bandung", "Jakarta"], result.Data!.Select(c => c.Name));
    }
}
