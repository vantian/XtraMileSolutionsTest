using Mediator;
using WeatherExplorer.Api.Application.Modules.Countries.Dtos;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.Api.Application.Modules.Countries.Queries;

/// <summary>Query behind <c>GET /api/countries</c> (FR-01).</summary>
public sealed record GetCountriesQuery : IQuery<IReadOnlyList<CountryDto>>;

/// <summary>
/// Returns a clean country list for the Country dropdown: entries with invalid codes or blank names are dropped,
/// codes are upper-cased, duplicates (by code) are removed keeping the first, and results are sorted by name.
/// </summary>
/// <param name="countryService">Location provider.</param>
public sealed class GetCountriesQueryHandler(ICountryService countryService)
    : IQueryHandler<GetCountriesQuery, IReadOnlyList<CountryDto>>
{
    /// <summary>Fetches and normalizes countries.</summary>
    /// <param name="query">The (parameterless) query.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Sorted, de-duplicated countries.</returns>
    public async ValueTask<IReadOnlyList<CountryDto>> Handle(GetCountriesQuery query, CancellationToken cancellationToken)
    {
        var countries = await countryService.GetCountriesAsync(cancellationToken);

        return countries
            .Where(c => !string.IsNullOrWhiteSpace(c.Name) && CountryCode.TryCreate(c.Code, out _))
            .Select(c => new CountryDto(CountryCode.Create(c.Code).Value, c.Name.Trim()))
            .DistinctBy(c => c.Code)
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
