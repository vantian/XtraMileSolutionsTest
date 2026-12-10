using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using XtrailePraticalTest.Infrastructure.Persistence.Seeders;

namespace XtrailePraticalTest.Infrastructure.Persistence;

public static partial class DatabaseInitializer {

    /// <summary>
    /// Creates the schema if needed, then seeds countries and cities.
    /// A seeding failure (provider down, bad payload) is logged and does not stop the app; the table stays empty,
    /// so the next start tries again.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default) {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        await provider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync(cancellationToken);

        try {
            await provider.GetRequiredService<CountrySeeder>().SeedAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException) {
            LogSeedFailed(provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer)), ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Country seeding failed; the country list stays empty until the next start")]
    private static partial void LogSeedFailed(ILogger logger, Exception exception);
}
