using FluentValidation;
using Mediator;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Application.Common.Validation;
using WeatherExplorer.Api.Application.Modules.Cities.Dtos;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.Api.Application.Modules.Cities.Queries;

/// <summary>Query behind <c>GET /api/countries/{countryCode}/cities</c> (FR-02).</summary>
/// <param name="CountryCode">ISO alpha-2 code from the route; case-insensitive.</param>
public sealed record GetCitiesQuery(string CountryCode) : IQuery<IReadOnlyList<CityDto>>;

/// <summary>Rejects malformed country codes with HTTP 400 before any provider call is made.</summary>
public sealed class GetCitiesQueryValidator : AbstractValidator<GetCitiesQuery>
{
    /// <summary>Configures the rules.</summary>
    public GetCitiesQueryValidator() => RuleFor(q => q.CountryCode).MustBeCountryCode();
}

/// <summary>
/// Returns the cities of a country for the City dropdown: names are trimmed, blanks dropped,
/// duplicates removed case-insensitively and results sorted alphabetically.
/// An unknown country yields <see cref="NotFoundException"/> (HTTP 404).
/// </summary>
/// <param name="countryService">Location provider.</param>
public sealed class GetCitiesQueryHandler(ICountryService countryService)
    : IQueryHandler<GetCitiesQuery, IReadOnlyList<CityDto>>
{
    /// <summary>Fetches and normalizes cities.</summary>
    /// <param name="query">Validated query.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Sorted, de-duplicated cities.</returns>
    /// <exception cref="NotFoundException">The country is unknown to the provider.</exception>
    public async ValueTask<IReadOnlyList<CityDto>> Handle(GetCitiesQuery query, CancellationToken cancellationToken)
    {
        var countryCode = CountryCode.Create(query.CountryCode).Value;
        var cities = await countryService.GetCitiesAsync(countryCode, cancellationToken)
            ?? throw new NotFoundException("Country", countryCode);

        return cities
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(name => new CityDto(name, countryCode))
            .ToList();
    }
}
