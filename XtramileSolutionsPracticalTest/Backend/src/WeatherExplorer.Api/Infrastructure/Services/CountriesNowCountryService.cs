using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using WeatherExplorer.Api.Application.Modules.Countries.Dtos;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Infrastructure.Options;

namespace WeatherExplorer.Api.Infrastructure.Services;

/// <summary>
/// <see cref="ICountryService"/> backed by CountriesNow (<c>GET api/v0.1/countries</c>; contract verified manually on 2026-12-10).
/// That single endpoint returns every country with its ISO-2 code and cities (~1 MB), so one request is fetched,
/// indexed by code and cached; both country and city lookups are then served from memory.
/// Only successful snapshots are cached — a failed fetch throws and the next request retries the provider.
/// </summary>
/// <param name="httpClient">Typed client with base address, timeouts and retries configured in DI.</param>
/// <param name="cache">Process-wide memory cache.</param>
/// <param name="options">Provider options (cache duration).</param>
/// <param name="logger">Structured logger.</param>
public sealed partial class CountriesNowCountryService(
    HttpClient httpClient,
    IMemoryCache cache,
    IOptions<CountriesOptions> options,
    ILogger<CountriesNowCountryService> logger) : ICountryService
{
    private const string ProviderName = "Country provider";
    private const string CountriesPath = "api/v0.1/countries";
    private static readonly object CacheKey = new();

    /// <inheritdoc />
    public async Task<IReadOnlyList<CountryDto>> GetCountriesAsync(CancellationToken cancellationToken)
    {
        var snapshot = await GetSnapshotAsync(cancellationToken);
        return snapshot.Values.Select(c => new CountryDto(c.Code, c.Name)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>?> GetCitiesAsync(string countryCode, CancellationToken cancellationToken)
    {
        var snapshot = await GetSnapshotAsync(cancellationToken);
        return snapshot.TryGetValue(countryCode, out var country) ? country.Cities : null;
    }

    /// <summary>Returns the cached snapshot, fetching it when absent or expired.</summary>
    private async Task<IReadOnlyDictionary<string, CountrySnapshot>> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out IReadOnlyDictionary<string, CountrySnapshot>? cached) && cached is not null)
        {
            return cached;
        }

        var snapshot = await ProviderCall.ExecuteAsync(ProviderName, FetchAsync, cancellationToken);
        cache.Set(CacheKey, snapshot, TimeSpan.FromMinutes(options.Value.CacheDurationMinutes));
        LogSnapshotCached(logger, snapshot.Count, options.Value.CacheDurationMinutes);
        return snapshot;
    }

    /// <summary>Downloads and validates the provider payload, then indexes it by uppercase ISO-2 code.</summary>
    private async Task<IReadOnlyDictionary<string, CountrySnapshot>> FetchAsync(CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(new Uri(CountriesPath, UriKind.Relative), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            LogProviderStatus(logger, (int)response.StatusCode);
            throw ProviderCall.UnexpectedStatus(ProviderName, response.StatusCode);
        }

        var payload = await response.Content.ReadFromJsonAsync<CountriesNowResponse>(JsonSerializerOptions.Web, cancellationToken);
        if (payload is not { Error: false, Data: { Count: > 0 } data })
        {
            LogInvalidPayload(logger);
            throw ProviderCall.InvalidPayload(ProviderName);
        }

        // Entries without a usable code or name are skipped; the Application handlers apply the final clean-up rules.
        return data
            .Where(c => !string.IsNullOrWhiteSpace(c.Iso2) && !string.IsNullOrWhiteSpace(c.Country))
            .GroupBy(c => c.Iso2!.Trim().ToUpperInvariant())
            .ToDictionary(
                g => g.Key,
                g => new CountrySnapshot(g.Key, g.First().Country!.Trim(), g.First().Cities ?? []),
                StringComparer.OrdinalIgnoreCase);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Cached {CountryCount} countries from the country provider for {CacheMinutes} minutes")]
    private static partial void LogSnapshotCached(ILogger logger, int countryCount, int cacheMinutes);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Country provider returned HTTP {StatusCode}")]
    private static partial void LogProviderStatus(ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Country provider returned an error flag or an empty payload")]
    private static partial void LogInvalidPayload(ILogger logger);

    /// <summary>Indexed country entry held in the cache.</summary>
    private sealed record CountrySnapshot(string Code, string Name, IReadOnlyList<string> Cities);

    /// <summary>Wire format of <c>GET api/v0.1/countries</c>: <c>{"error":false,"msg":"...","data":[...]}</c>.</summary>
    private sealed record CountriesNowResponse(bool Error, string? Msg, IReadOnlyList<CountriesNowCountry>? Data);

    /// <summary>Wire format of one country: <c>{"iso2":"ID","iso3":"IDN","country":"Indonesia","cities":[...]}</c>.</summary>
    private sealed record CountriesNowCountry(string? Iso2, string? Country, IReadOnlyList<string>? Cities);
}
