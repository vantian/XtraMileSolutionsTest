using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using XtrailePraticalTest.Application.Features.WeatherNote.Commands;
using XtrailePraticalTest.Domain.Entities;
using XtrailePraticalTest.Infrastructure.Persistence;
using XtrailePraticalTest.Infrastructure.Repositories;

namespace XtrailePraticalTest.Tests.Application;

public sealed class CreateWeatherNoteCommandHandlerTests : IDisposable {

    private static readonly DateTimeOffset _now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    private readonly AppDbContext _dbContext;

    private readonly CreateWeatherNoteCommandHandler _handler;

    public CreateWeatherNoteCommandHandlerTests() {
        _connection.Open();
        _dbContext = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _dbContext.Database.EnsureCreated();

        var timeProvider = Substitute.For<TimeProvider>();
        timeProvider.GetUtcNow().Returns(_now);

        _handler = new CreateWeatherNoteCommandHandler(
            new CountryRepository(_dbContext),
            new WeatherNoteRepository(_dbContext),
            timeProvider);
    }

    [Fact]
    public async Task Handle_KnownCity_PersistsNote() {
        var cityId = await SeedCityAsync();

        var result = await _handler.Handle(new CreateWeatherNoteCommand(cityId, "  Heavy rain  "), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        _dbContext.ChangeTracker.Clear();
        var saved = await _dbContext.WeatherNotes.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(result.Data!.Id, saved.Id);
        Assert.Equal(cityId, saved.CityId);
        Assert.Equal("Heavy rain", saved.Note);
        Assert.Equal(_now.UtcDateTime, saved.CreatedAtUtc);
    }

    [Fact]
    public async Task Handle_UnknownCity_ReturnsNotFoundAndSavesNothing() {
        var result = await _handler.Handle(new CreateWeatherNoteCommand(Guid.NewGuid(), "Heavy rain"), TestContext.Current.CancellationToken);

        Assert.Equal(404, result.StatusCode);
        Assert.Empty(_dbContext.WeatherNotes);
    }

    public void Dispose() {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    private async Task<Guid> SeedCityAsync() {
        var country = Country.Create("IDN", "Indonesia");
        _dbContext.Countries.Add(country);
        var city = City.Create(country.Id, "Jakarta");
        _dbContext.Cities.Add(city);
        await _dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        return city.Id;
    }
}
