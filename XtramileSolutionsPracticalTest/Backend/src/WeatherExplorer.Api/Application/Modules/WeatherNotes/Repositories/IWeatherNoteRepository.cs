using WeatherExplorer.Api.Domain.Entities;

namespace WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;

/// <summary>
/// Purpose-specific persistence contract for weather notes (deliberately not a generic repository).
/// Implemented in Infrastructure with EF Core over SQLite in-memory. Reads are no-tracking; nothing
/// returned here exposes <c>IQueryable</c>.
/// </summary>
public interface IWeatherNoteRepository
{
    /// <summary>
    /// Adds the note <b>and commits it</b> (calls <c>SaveChangesAsync</c>) before returning,
    /// so a 201 response is only ever sent for data that has actually been persisted.
    /// </summary>
    /// <param name="note">A note produced by <see cref="WeatherNote.Create"/>.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>A task that completes once the note is stored.</returns>
    Task AddAsync(WeatherNote note, CancellationToken cancellationToken);

    /// <summary>Loads a single note.</summary>
    /// <param name="id">Note identifier.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>The note, or <see langword="null"/> when it does not exist.</returns>
    Task<WeatherNote?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Lists notes newest first, optionally filtered by location.</summary>
    /// <param name="countryCode">Uppercase ISO alpha-2 filter, or <see langword="null"/> for all countries.</param>
    /// <param name="cityName">Trimmed city filter (case-insensitive), or <see langword="null"/> for all cities.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Matching notes ordered by <see cref="WeatherNote.CreatedAtUtc"/> descending.</returns>
    Task<IReadOnlyList<WeatherNote>> ListAsync(string? countryCode, string? cityName, CancellationToken cancellationToken);
}
