using Microsoft.EntityFrameworkCore;

namespace WeatherExplorer.Api.Infrastructure.Persistence;

/// <summary>Creates the in-memory schema once at startup.</summary>
public static class DatabaseInitializer
{
    /// <summary>
    /// Opens the <see cref="SqliteKeeperConnection"/> (so the database outlives this scope) and runs
    /// <c>EnsureCreatedAsync</c>. Migrations are unnecessary because the database starts empty on every launch.
    /// Called from the composition root before the app starts serving requests.
    /// </summary>
    /// <param name="services">Root service provider.</param>
    /// <param name="cancellationToken">Startup cancellation.</param>
    /// <returns>A task that completes when the schema exists.</returns>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        _ = services.GetRequiredService<SqliteKeeperConnection>();

        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<WeatherExplorerDbContext>();
        await context.Database.EnsureCreatedAsync(cancellationToken);
    }
}
