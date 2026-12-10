using Microsoft.EntityFrameworkCore;
using XtrailePraticalTest.Application.Interfaces;
using XtrailePraticalTest.Domain.Entities;
using XtrailePraticalTest.Infrastructure.Persistence;

namespace XtrailePraticalTest.Infrastructure.Repositories;

public sealed class WeatherNoteRepository(AppDbContext dbContext) : IWeatherNoteRepository {

    public async Task AddAsync(WeatherNote weatherNote, CancellationToken cancellationToken) {
        dbContext.WeatherNotes.Add(weatherNote);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<WeatherNote?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.WeatherNotes
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public async Task<IReadOnlyList<WeatherNote>> GetByCityIdAsync(Guid cityId, CancellationToken cancellationToken) =>
        await dbContext.WeatherNotes
            .AsNoTracking()
            .Where(n => n.CityId == cityId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .ToListAsync(cancellationToken);
}
