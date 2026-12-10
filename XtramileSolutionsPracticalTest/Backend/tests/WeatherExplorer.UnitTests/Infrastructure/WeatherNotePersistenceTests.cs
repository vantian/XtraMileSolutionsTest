using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Commands;
using WeatherExplorer.Api.Domain.Entities;
using WeatherExplorer.Api.Infrastructure.Repositories;
using WeatherExplorer.UnitTests.Application;

namespace WeatherExplorer.UnitTests.Infrastructure;

/// <summary>
/// Assessment §4: command handlers verifying EF Core state changes and persistence rules — run against real
/// SQLite in-memory (not a fake), with every assertion made through a fresh DbContext.
/// </summary>
public sealed class WeatherNotePersistenceTests : IAsyncLifetime
{
    private SqliteTestDatabase _database = null!;

    /// <inheritdoc />
    public async ValueTask InitializeAsync() => _database = await SqliteTestDatabase.CreateAsync(TestContext.Current.CancellationToken);

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _database.DisposeAsync();

    /// <summary>The command handler + real repository commit the note; a separate context sees exactly one normalized row.</summary>
    [Fact]
    public async Task CreateCommand_PersistsNote_VisibleFromFreshContext()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var writeContext = _database.NewContext();
        var handler = new CreateWeatherNoteCommandHandler(new WeatherNoteRepository(writeContext), new FixedTimeProvider(TestData.NowUtc));

        // Act
        var dto = await handler.Handle(new CreateWeatherNoteCommand("id", " Bogor ", "Cloudy, good for a walk."), ct);

        // Assert: read back through an independent context and connection
        await using var readContext = _database.NewContext();
        var stored = await readContext.WeatherNotes.AsNoTracking().SingleAsync(ct);
        Assert.Equal(dto.Id, stored.Id);
        Assert.Equal("ID", stored.CountryCode);
        Assert.Equal("Bogor", stored.CityName);
        Assert.Equal("Cloudy, good for a walk.", stored.Note);
        Assert.Equal(TestData.NowUtc, stored.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, stored.CreatedAtUtc.Kind); // value converter restores UTC kind
    }

    /// <summary>GetById finds a stored note and returns null for unknown IDs.</summary>
    [Fact]
    public async Task GetById_ReturnsStoredNoteOrNull()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var note = WeatherNote.Create("ID", "Bogor", "hello", TestData.NowUtc);
        await using (var context = _database.NewContext())
        {
            await new WeatherNoteRepository(context).AddAsync(note, ct);
        }

        await using var readContext = _database.NewContext();
        var repository = new WeatherNoteRepository(readContext);

        // Act
        var found = await repository.GetByIdAsync(note.Id, ct);
        var missing = await repository.GetByIdAsync(Guid.NewGuid(), ct);

        // Assert
        Assert.NotNull(found);
        Assert.Equal("hello", found.Note);
        Assert.Null(missing);
    }

    /// <summary>Filters by country and (case-insensitively) by city, ordering newest first.</summary>
    [Fact]
    public async Task List_FiltersAndOrdersNewestFirst()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(
            WeatherNote.Create("ID", "Bogor", "bogor-old", TestData.NowUtc.AddHours(-2)),
            WeatherNote.Create("ID", "Bogor", "bogor-new", TestData.NowUtc),
            WeatherNote.Create("ID", "Jakarta", "jakarta", TestData.NowUtc.AddHours(-1)),
            WeatherNote.Create("US", "Boston", "boston", TestData.NowUtc.AddHours(-3)));
        await using var context = _database.NewContext();
        var repository = new WeatherNoteRepository(context);

        // Act
        var all = await repository.ListAsync(null, null, ct);
        var indonesia = await repository.ListAsync("ID", null, ct);
        var bogor = await repository.ListAsync("ID", "BOGOR", ct);
        var none = await repository.ListAsync("FR", null, ct);

        // Assert
        Assert.Equal(["bogor-new", "jakarta", "bogor-old", "boston"], all.Select(n => n.Note));
        Assert.Equal(["bogor-new", "jakarta", "bogor-old"], indonesia.Select(n => n.Note));
        Assert.Equal(["bogor-new", "bogor-old"], bogor.Select(n => n.Note));
        Assert.Empty(none);
    }

    /// <summary>Reads use AsNoTracking: nothing is left in the change tracker after queries.</summary>
    [Fact]
    public async Task Reads_DoNotTrackEntities()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var note = WeatherNote.Create("ID", "Bogor", "hello", TestData.NowUtc);
        await SeedAsync(note);
        await using var context = _database.NewContext();
        var repository = new WeatherNoteRepository(context);

        // Act
        await repository.GetByIdAsync(note.Id, ct);
        await repository.ListAsync("ID", "Bogor", ct);

        // Assert
        Assert.Empty(context.ChangeTracker.Entries());
    }

    /// <summary>CHECK constraints reject invalid rows even when the Domain factory is bypassed with raw SQL.</summary>
    [Theory]
    [InlineData("id", "Bogor", "note")]   // lowercase country
    [InlineData("IDN", "Bogor", "note")]  // three letters
    [InlineData("ID", "  ", "note")]      // blank city
    [InlineData("ID", "Bogor", "")]       // empty note
    public async Task Database_RejectsInvalidRows(string country, string city, string text)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var context = _database.NewContext();

        // Act
        var exception = await Assert.ThrowsAsync<SqliteException>(() => context.Database.ExecuteSqlAsync(
            $"INSERT INTO WeatherNotes (Id, CountryCode, CityName, Note, CreatedAtUtc) VALUES ({Guid.NewGuid()}, {country}, {city}, {text}, {TestData.NowUtc})",
            ct));

        // Assert
        Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Documents the lifetime rule: data survives individual contexts while the keeper is open,
    /// and disappears once the keeper (the last connection) closes — as on process restart.
    /// </summary>
    [Fact]
    public async Task Database_LivesOnlyWhileKeeperIsOpen()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(WeatherNote.Create("ID", "Bogor", "hello", TestData.NowUtc));
        var connectionString = _database.ConnectionString;

        // Act
        await _database.DisposeAsync();
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM sqlite_master WHERE name = 'WeatherNotes'";
        var tableCount = (long)(await command.ExecuteScalarAsync(ct))!;

        // Assert: a brand-new empty database, schema gone
        Assert.Equal(0, tableCount);
    }

    private async Task SeedAsync(params WeatherNote[] notes)
    {
        await using var context = _database.NewContext();
        var repository = new WeatherNoteRepository(context);
        foreach (var note in notes)
        {
            await repository.AddAsync(note, TestContext.Current.CancellationToken);
        }
    }
}
