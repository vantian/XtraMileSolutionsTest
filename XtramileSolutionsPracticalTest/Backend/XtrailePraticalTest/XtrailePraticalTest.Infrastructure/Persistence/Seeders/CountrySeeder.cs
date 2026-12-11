using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using XtrailePraticalTest.Domain.Entities;
using XtrailePraticalTest.Infrastructure.Services;

namespace XtrailePraticalTest.Infrastructure.Persistence.Seeders;

public sealed partial class CountrySeeder(
    CountriesNowService countriesNowService,
    AppDbContext dbContext,
    ILogger<CountrySeeder> logger) {

    private static readonly string[] _seedCountryCodes = ["IDN", "AUS", "USA"];

    public async Task SeedAsync(CancellationToken cancellationToken = default) {
        if (await dbContext.Countries.AnyAsync(cancellationToken)) {
            LogAlreadySeeded(logger);
            return;
        }

        var providerCountries = await countriesNowService.GetCountriesAsync(cancellationToken);

        var selectedCountries = providerCountries
            .Where(c => _seedCountryCodes.Contains(c.Iso3))
            .DistinctBy(c => c.Iso3)
            .ToList();

        var missingCodes = _seedCountryCodes.Except(selectedCountries.Select(c => c.Iso3)).ToList();
        if (missingCodes.Count > 0) {
            LogMissingCountries(logger, string.Join(", ", missingCodes));
        }

        var cityCount = 0;
        foreach (var source in selectedCountries) {
            var country = Country.Create(source.Iso3, source.Name);
            dbContext.Countries.Add(country);

            var cities = source.Cities
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(name => City.Create(country.Id, name))
                .ToList();

            dbContext.Cities.AddRange(cities);
            cityCount += cities.Count;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        LogSeeded(logger, selectedCountries.Count, cityCount);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Countries already seeded; skipping")]
    private static partial void LogAlreadySeeded(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Country provider did not return: {CountryCodes}")]
    private static partial void LogMissingCountries(ILogger logger, string countryCodes);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {CountryCount} countries and {CityCount} cities")]
    private static partial void LogSeeded(ILogger logger, int countryCount, int cityCount);
}
