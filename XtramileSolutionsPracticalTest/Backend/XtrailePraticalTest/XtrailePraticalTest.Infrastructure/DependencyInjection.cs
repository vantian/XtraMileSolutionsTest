using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using XtrailePraticalTest.Application.Interfaces;
using XtrailePraticalTest.Infrastructure.Persistence;
using XtrailePraticalTest.Infrastructure.Persistence.Seeders;
using XtrailePraticalTest.Infrastructure.Repositories;
using XtrailePraticalTest.Infrastructure.Services;

namespace XtrailePraticalTest.Infrastructure;

public static class DependencyInjection {

    private const int CountriesNowTimeoutSeconds = 30;
    private const int OpenWeatherMapTimeoutSeconds = 10;

    public static IServiceCollection RegisterServices(this IServiceCollection services, IConfiguration configuration) {

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");
        services.AddSingleton(_ => new InMemoryDatabaseKeeper(connectionString));
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<IWeatherNoteRepository, WeatherNoteRepository>();

        var countriesNowBaseUrl = configuration["CountriesNow:BaseUrl"]
            ?? throw new InvalidOperationException("'CountriesNow:BaseUrl' is not configured.");
        services.AddHttpClient<CountriesNowService>(client => {
            client.BaseAddress = new Uri(countriesNowBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(CountriesNowTimeoutSeconds);
        });
        services.AddScoped<CountrySeeder>();

        var openWeatherMapBaseUrl = configuration["OpenWeatherMap:BaseUrl"]
            ?? throw new InvalidOperationException("'OpenWeatherMap:BaseUrl' is not configured.");
        services.AddHttpClient<IWeatherService, OpenWeatherMapService>(client => {
            client.BaseAddress = new Uri(openWeatherMapBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(OpenWeatherMapTimeoutSeconds);
        }).RemoveAllLoggers();

        return services;
    }
}
