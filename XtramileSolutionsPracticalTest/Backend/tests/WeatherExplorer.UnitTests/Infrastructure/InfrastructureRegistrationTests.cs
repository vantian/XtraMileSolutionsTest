using Mediator;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WeatherExplorer.Api.Application;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Application.Modules.Weather.Services;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Commands;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Queries;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;
using WeatherExplorer.Api.Infrastructure;
using WeatherExplorer.Api.Infrastructure.Options;
using WeatherExplorer.Api.Infrastructure.Persistence;
using WeatherExplorer.Api.Infrastructure.Services;

namespace WeatherExplorer.UnitTests.Infrastructure;

/// <summary>
/// Composes the real Application + Infrastructure registrations (as the host will) to catch wiring errors early:
/// unresolvable services, invalid resilience timeout settings and the database lifetime across DI scopes.
/// No HTTP request is sent: provider clients are only constructed, and the note flow uses the database alone.
/// </summary>
public sealed class InfrastructureRegistrationTests : IAsyncDisposable
{
    private readonly ServiceProvider _provider;

    /// <summary>Builds the container from in-memory configuration with a unique database name.</summary>
    public InfrastructureRegistrationTests()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:ConnectionString"] = $"Data Source=di-{Guid.NewGuid():N};Mode=Memory;Cache=Shared",
            ["OpenWeatherMap:BaseUrl"] = "https://weather.invalid/",
            ["OpenWeatherMap:ApiKey"] = "unit-test-key",
            ["OpenWeatherMap:TimeoutSeconds"] = "15",
            ["Countries:BaseUrl"] = "https://countries.invalid/",
            ["Countries:TimeoutSeconds"] = "15",
            ["Countries:CacheDurationMinutes"] = "60",
        }).Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure();

        // The location check would call the provider; replace only that service so this test stays offline.
        services.AddScoped<ICountryService>(_ => Application.TestData.CountryService());

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    /// <summary>Typed clients resolve, which also builds and validates their resilience pipelines and base addresses.</summary>
    [Fact]
    public void ProviderClients_ResolveWithValidResilienceConfiguration()
    {
        // Arrange
        using var scope = _provider.CreateScope();

        // Act
        var weatherService = scope.ServiceProvider.GetRequiredService<IWeatherService>();
        var countryService = ActivatorUtilities.CreateInstance<CountriesNowCountryService>(
            scope.ServiceProvider,
            scope.ServiceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(typeof(ICountryService).Name));

        // Assert
        Assert.IsType<OpenWeatherMapWeatherService>(weatherService);
        Assert.NotNull(countryService);
        Assert.Equal(15, _provider.GetRequiredService<IOptions<OpenWeatherMapOptions>>().Value.TimeoutSeconds);
    }

    /// <summary>
    /// End-to-end through Mediator with real persistence: a note created in one DI scope (one request) is readable
    /// from another scope, proving the keeper keeps the shared in-memory database alive between scoped contexts.
    /// </summary>
    [Fact]
    public async Task NoteCreatedInOneScope_IsReadableFromAnother()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await _provider.InitializeDatabaseAsync(ct);

        // Act
        Guid id;
        await using (var writeScope = _provider.CreateAsyncScope())
        {
            var mediator = writeScope.ServiceProvider.GetRequiredService<IMediator>();
            id = (await mediator.Send(new CreateWeatherNoteCommand("ID", "Bogor", "Persisted across scopes"), ct)).Id;
        }

        await using var readScope = _provider.CreateAsyncScope();
        var note = await readScope.ServiceProvider.GetRequiredService<IMediator>().Send(new GetWeatherNoteByIdQuery(id), ct);

        // Assert
        Assert.Equal("Persisted across scopes", note.Note);
        Assert.IsType<Api.Infrastructure.Repositories.WeatherNoteRepository>(readScope.ServiceProvider.GetRequiredService<IWeatherNoteRepository>());
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _provider.DisposeAsync();
}
