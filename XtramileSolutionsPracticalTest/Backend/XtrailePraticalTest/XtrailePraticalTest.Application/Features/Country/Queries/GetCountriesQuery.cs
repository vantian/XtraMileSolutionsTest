using Mediator;
using XtrailePraticalTest.Application.Abstractions;
using XtrailePraticalTest.Application.Features.Country.DTOs;
using XtrailePraticalTest.Application.Features.Country.Mappers;
using XtrailePraticalTest.Application.Interfaces;

namespace XtrailePraticalTest.Application.Features.Country.Queries;

public sealed record GetCountriesQuery : IQuery<Result<IReadOnlyList<CountryDto>>>;

public sealed class GetCountriesQueryHandler(ICountryRepository countryRepository)
    : IQueryHandler<GetCountriesQuery, Result<IReadOnlyList<CountryDto>>> {

    public async ValueTask<Result<IReadOnlyList<CountryDto>>> Handle(GetCountriesQuery query, CancellationToken cancellationToken) {
        var countries = await countryRepository.GetAllAsync(cancellationToken);

        return Result<IReadOnlyList<CountryDto>>.Success(countries.Select(c => c.ToDto()).ToList());
    }
}
