using XtrailePraticalTest.Domain.Entities;

namespace XtrailePraticalTest.Application.Interfaces;

public interface ICountryRepository {

    Task<IReadOnlyList<Country>> GetAllAsync(CancellationToken cancellationToken);

    Task<Country?> GetByThreeCodeAsync(string threeCode, CancellationToken cancellationToken);

    Task<IReadOnlyList<City>> GetCitiesAsync(Guid countryId, CancellationToken cancellationToken);

    Task<City?> GetCityByIdAsync(Guid cityId, CancellationToken cancellationToken);
}
