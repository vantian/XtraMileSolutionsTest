using FluentValidation;
using Mediator;
using Microsoft.Extensions.Caching.Memory;
using XtrailePraticalTest.Application.Abstractions;
using XtrailePraticalTest.Application.Features.Country.DTOs;
using XtrailePraticalTest.Application.Features.Country.Mappers;
using XtrailePraticalTest.Application.Interfaces;
using CountryEntity = XtrailePraticalTest.Domain.Entities.Country;

namespace XtrailePraticalTest.Application.Features.Country.Queries;

public sealed record GetCitiesByCountryQuery(string CountryCode) : IQuery<Result<IReadOnlyList<CityDto>>>;

public sealed class GetCitiesByCountryQueryValidator : AbstractValidator<GetCitiesByCountryQuery> {

    private const string InvalidCountryCodeMessage = "Country code must be a 3-letter ISO code, e.g. IDN.";

    public GetCitiesByCountryQueryValidator() {
        RuleFor(q => q.CountryCode)
            .NotEmpty()
            .Length(CountryEntity.ThreeCodeLength).WithMessage(InvalidCountryCodeMessage)
            .Matches("^[A-Za-z]+$").WithMessage(InvalidCountryCodeMessage);
    }
}

public sealed class GetCitiesByCountryQueryHandler(ICountryRepository countryRepository, IMemoryCache memoryCache)
    : IQueryHandler<GetCitiesByCountryQuery, Result<IReadOnlyList<CityDto>>> {

    private const string CacheKeyPrefix = "cities-by-country:";

    private static readonly TimeSpan _cacheDuration = TimeSpan.FromHours(1);

    public async ValueTask<Result<IReadOnlyList<CityDto>>> Handle(GetCitiesByCountryQuery query, CancellationToken cancellationToken) {
        var countryCode = query.CountryCode.ToUpperInvariant();
        var cacheKey = CacheKeyPrefix + countryCode;

        if (memoryCache.TryGetValue(cacheKey, out IReadOnlyList<CityDto>? cachedCities) && cachedCities is not null) {
            return Result<IReadOnlyList<CityDto>>.Success(cachedCities);
        }

        var country = await countryRepository.GetByThreeCodeAsync(countryCode, cancellationToken);
        if (country is null) {
            return Result<IReadOnlyList<CityDto>>.NotFound($"Country '{countryCode}' was not found.");
        }

        var cities = await countryRepository.GetCitiesAsync(country.Id, cancellationToken);
        IReadOnlyList<CityDto> cityDtos = cities.Select(c => c.ToDto()).ToList();

        memoryCache.Set(cacheKey, cityDtos, _cacheDuration);

        return Result<IReadOnlyList<CityDto>>.Success(cityDtos);
    }
}
