using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Application.Modules.Weather.Services;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;
using WeatherExplorer.Api.Infrastructure.Options;
using WeatherExplorer.Api.Infrastructure.Persistence;
using WeatherExplorer.Api.Infrastructure.Repositories;
using WeatherExplorer.Api.Infrastructure.Services;

namespace WeatherExplorer.Api.Infrastructure;

/// <summary>Registers Infrastructure implementations of the Application interfaces.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds validated options, the SQLite keeper and scoped DbContext, the repository, and the two typed provider clients.
    /// Options are validated at startup so misconfiguration fails fast instead of on the first request.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection for chaining.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        AddValidatedOptions<DatabaseOptions>(services, DatabaseOptions.SectionName);
        AddValidatedOptions<OpenWeatherMapOptions>(services, OpenWeatherMapOptions.SectionName);
        AddValidatedOptions<CountriesOptions>(services, CountriesOptions.SectionName);

        // Persistence: singleton keeper keeps the shared in-memory database alive; contexts are per request.
        services.AddSingleton<SqliteKeeperConnection>();
        services.AddDbContext<WeatherExplorerDbContext>((sp, builder) =>
            builder.UseSqlite(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));
        services.AddScoped<IWeatherNoteRepository, WeatherNoteRepository>();

        // Location provider: successful snapshots cached in memory.
        services.AddMemoryCache();
        services.AddHttpClient<ICountryService, CountriesNowCountryService>((sp, client) =>
                client.BaseAddress = sp.GetRequiredService<IOptions<CountriesOptions>>().Value.BaseUrl)
            .AddStandardResilienceHandler()
            .Configure((resilience, sp) =>
                ApplyTimeouts(resilience, sp.GetRequiredService<IOptions<CountriesOptions>>().Value.TimeoutSeconds));

        // Weather provider: default HTTP logging removed because request URIs contain the API key.
        services.AddHttpClient<IWeatherService, OpenWeatherMapWeatherService>((sp, client) =>
                client.BaseAddress = sp.GetRequiredService<IOptions<OpenWeatherMapOptions>>().Value.BaseUrl)
            .RemoveAllLoggers()
            .AddStandardResilienceHandler()
            .Configure((resilience, sp) =>
                ApplyTimeouts(resilience, sp.GetRequiredService<IOptions<OpenWeatherMapOptions>>().Value.TimeoutSeconds));

        return services;
    }

    /// <summary>Binds a section, validates data annotations, and forces validation at host start.</summary>
    private static void AddValidatedOptions<TOptions>(IServiceCollection services, string sectionName)
        where TOptions : class =>
        services.AddOptions<TOptions>().BindConfiguration(sectionName).ValidateDataAnnotations().ValidateOnStart();

    /// <summary>
    /// Bounds provider latency: each attempt gets the configured timeout and the whole call (including one retry of a
    /// transient failure such as 5xx, 408 or 429 on these idempotent GETs) gets twice that. The circuit breaker's
    /// sampling window must be at least twice the attempt timeout.
    /// </summary>
    private static void ApplyTimeouts(HttpStandardResilienceOptions resilience, int timeoutSeconds)
    {
        var attempt = TimeSpan.FromSeconds(timeoutSeconds);
        resilience.AttemptTimeout.Timeout = attempt;
        resilience.TotalRequestTimeout.Timeout = attempt * 2;
        resilience.Retry.MaxRetryAttempts = 1;
        resilience.CircuitBreaker.SamplingDuration = attempt * 2;
    }
}
