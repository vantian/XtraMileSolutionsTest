using Microsoft.EntityFrameworkCore;
using WeatherExplorer.Api.Domain.Entities;
using WeatherExplorer.Api.Infrastructure.Persistence.Configurations;

namespace WeatherExplorer.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core unit of work over the SQLite in-memory database. Registered <b>scoped</b> (one per HTTP request);
/// each instance opens its own connection to the shared-cache database kept alive by <see cref="SqliteKeeperConnection"/>.
/// Only repositories in Infrastructure use it; it is never injected into endpoints or handlers.
/// </summary>
/// <param name="options">Provider configuration supplied by DI.</param>
public sealed class WeatherExplorerDbContext(DbContextOptions<WeatherExplorerDbContext> options) : DbContext(options)
{
    /// <summary>Persisted weather notes.</summary>
    public DbSet<WeatherNote> WeatherNotes => Set<WeatherNote>();

    /// <summary>Applies the explicit entity configurations (mapping lives in Infrastructure, not on the Domain entity).</summary>
    /// <param name="modelBuilder">EF model builder.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new WeatherNoteConfiguration());
}
