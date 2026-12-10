using WeatherExplorer.Api.Application.Modules.Countries.Dtos;

namespace WeatherExplorer.Api.Application.Modules.Countries.Services;

/// <summary>
/// Location provider abstraction (countries and their cities). Implemented in Infrastructure
/// (CountriesNow); replaced by fakes in tests so no test touches the network.
/// Implementations may return raw provider data: sorting, de-duplication and normalization are
/// Application rules applied by the handlers.
/// </summary>
public interface ICountryService
{
    /// <summary>Returns every available country.</summary>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Countries with ISO alpha-2 codes.</returns>
    /// <exception cref="Common.Exceptions.UpstreamServiceException">Provider failure.</exception>
    Task<IReadOnlyList<CountryDto>> GetCountriesAsync(CancellationToken cancellationToken);

    /// <summary>Returns the city names of a country.</summary>
    /// <param name="countryCode">Normalized uppercase ISO alpha-2 code.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>City names, or <see langword="null"/> when the provider does not know the country.</returns>
    /// <exception cref="Common.Exceptions.UpstreamServiceException">Provider failure.</exception>
    Task<IReadOnlyList<string>?> GetCitiesAsync(string countryCode, CancellationToken cancellationToken);
}
