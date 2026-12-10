using Microsoft.EntityFrameworkCore;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;
using WeatherExplorer.Api.Domain.Entities;
using WeatherExplorer.Api.Infrastructure.Persistence;

namespace WeatherExplorer.Api.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IWeatherNoteRepository"/>.
/// Every read uses <c>AsNoTracking()</c> explicitly (assessment §2) because results are mapped straight to DTOs and never
/// modified; queries are materialized here so no <see cref="IQueryable{T}"/> leaves Infrastructure.
/// </summary>
/// <param name="dbContext">Scoped context for the current request.</param>
public sealed class WeatherNoteRepository(WeatherExplorerDbContext dbContext) : IWeatherNoteRepository
{
    /// <inheritdoc />
    public async Task AddAsync(WeatherNote note, CancellationToken cancellationToken)
    {
        dbContext.WeatherNotes.Add(note);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<WeatherNote?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.WeatherNotes
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<WeatherNote>> ListAsync(string? countryCode, string? cityName, CancellationToken cancellationToken)
    {
        var query = dbContext.WeatherNotes.AsNoTracking();

        if (countryCode is not null)
        {
            query = query.Where(n => n.CountryCode == countryCode);
        }

        if (cityName is not null)
        {
            // Case-insensitive through the column's NOCASE collation.
            query = query.Where(n => n.CityName == cityName);
        }

        // Id (time-ordered GUID v7) breaks ties between notes created in the same instant.
        return await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .ThenByDescending(n => n.Id)
            .ToListAsync(cancellationToken);
    }
}
