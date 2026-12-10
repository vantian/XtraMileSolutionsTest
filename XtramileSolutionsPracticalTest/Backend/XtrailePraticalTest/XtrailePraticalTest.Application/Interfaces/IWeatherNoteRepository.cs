using XtrailePraticalTest.Domain.Entities;

namespace XtrailePraticalTest.Application.Interfaces;

public interface IWeatherNoteRepository {

    Task AddAsync(WeatherNote weatherNote, CancellationToken cancellationToken);

    Task<WeatherNote?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<WeatherNote>> GetByCityIdAsync(Guid cityId, CancellationToken cancellationToken);
}
