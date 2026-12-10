using Microsoft.EntityFrameworkCore;
using XtrailePraticalTest.Application.Interfaces;
using XtrailePraticalTest.Domain.Entities;
using XtrailePraticalTest.Infrastructure.Persistence;

namespace XtrailePraticalTest.Infrastructure.Repositories;

public sealed class CountryRepository(AppDbContext dbContext) : ICountryRepository {

    public async Task<IReadOnlyList<Country>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Countries
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<Country?> GetByThreeCodeAsync(string threeCode, CancellationToken cancellationToken) =>
        dbContext.Countries
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ThreeCode == threeCode, cancellationToken);

    public async Task<IReadOnlyList<City>> GetCitiesAsync(Guid countryId, CancellationToken cancellationToken) =>
        await dbContext.Cities
            .AsNoTracking()
            .Where(c => c.CountryId == countryId)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<City?> GetCityByIdAsync(Guid cityId, CancellationToken cancellationToken) =>
        dbContext.Cities
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == cityId, cancellationToken);
}
