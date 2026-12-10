using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using XtrailePraticalTest.Domain.Entities;

namespace XtrailePraticalTest.Infrastructure.Persistence.Seeders;

/// <summary>
/// Seeds Indonesia, Australia and the USA with their cities from CountriesNow (<c>GET api/v0.1/countries</c>),
/// which returns every country with its ISO-3 code and city list in one response.
/// Runs only when the Countries table is empty, so restarts do not duplicate data.
/// </summary>
public sealed partial class CountrySeeder(HttpClient httpClient, AppDbContext dbContext, ILogger<CountrySeeder> logger) {

    private const string CountriesPath = "api/v0.1/countries";

    private static readonly string[] _seedCountryCodes = ["IDN", "AUS", "USA"];

    public async Task SeedAsync(CancellationToken cancellationToken = default) {
        if (await dbContext.Countries.AnyAsync(cancellationToken)) {
            LogAlreadySeeded(logger);
            return;
        }

        var payload = await httpClient.GetFromJsonAsync<CountriesNowResponse>(
            CountriesPath, JsonSerializerOptions.Web, cancellationToken);

        if (payload is not { Error: false, Data: { Count: > 0 } data }) {
            throw new InvalidOperationException("Country provider returned an error flag or an empty payload.");
        }

        var selected = data
            .Where(c => !string.IsNullOrWhiteSpace(c.Iso3) && !string.IsNullOrWhiteSpace(c.Country))
            .Where(c => _seedCountryCodes.Contains(c.Iso3!.Trim(), StringComparer.OrdinalIgnoreCase))
            .DistinctBy(c => c.Iso3!.Trim().ToUpperInvariant())
            .ToList();

        var missing = _seedCountryCodes.Except(selected.Select(c => c.Iso3!.Trim().ToUpperInvariant())).ToList();
        if (missing.Count > 0) {
            LogMissingCountries(logger, string.Join(", ", missing));
        }

        var cityCount = 0;
        foreach (var source in selected) {
            var country = Country.Create(source.Iso3!.ToUpperInvariant(), source.Country!);
            dbContext.Countries.Add(country);

            // The provider list can contain blanks and case-variant duplicates; the (CountryId, Name) index is unique.
            var cities = (source.Cities ?? [])
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(name => City.Create(country.Id, name))
                .ToList();

            dbContext.Cities.AddRange(cities);
            cityCount += cities.Count;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        LogSeeded(logger, selected.Count, cityCount);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Countries already seeded; skipping")]
    private static partial void LogAlreadySeeded(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Country provider did not return: {CountryCodes}")]
    private static partial void LogMissingCountries(ILogger logger, string countryCodes);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {CountryCount} countries and {CityCount} cities")]
    private static partial void LogSeeded(ILogger logger, int countryCount, int cityCount);

    /// <summary>Wire format: <c>{"error":false,"msg":"...","data":[...]}</c>.</summary>
    private sealed record CountriesNowResponse(bool Error, string? Msg, IReadOnlyList<CountriesNowCountry>? Data);

    /// <summary>Wire format of one country: <c>{"iso2":"ID","iso3":"IDN","country":"Indonesia","cities":[...]}</c>.</summary>
    private sealed record CountriesNowCountry(string? Iso3, string? Country, IReadOnlyList<string?>? Cities);
}
