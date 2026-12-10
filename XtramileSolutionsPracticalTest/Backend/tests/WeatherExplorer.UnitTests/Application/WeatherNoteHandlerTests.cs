using NSubstitute;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Commands;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Queries;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;
using WeatherExplorer.Api.Domain.Entities;

namespace WeatherExplorer.UnitTests.Application;

/// <summary>
/// Weather note command and query handlers with a mocked repository. Persistence against real SQLite
/// (state changes verified with a fresh DbContext) is covered by the Phase 4 repository tests.
/// </summary>
public sealed class WeatherNoteHandlerTests
{
    private readonly IWeatherNoteRepository _repository = Substitute.For<IWeatherNoteRepository>();

    /// <summary>The command normalizes input via the Domain factory, persists once and returns the stored values with the server timestamp.</summary>
    [Fact]
    public async Task Create_ValidCommand_PersistsNormalizedNoteAndReturnsIt()
    {
        // Arrange
        WeatherNote? persisted = null;
        _repository.AddAsync(Arg.Do<WeatherNote>(n => persisted = n), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var handler = new CreateWeatherNoteCommandHandler(_repository, new FixedTimeProvider(TestData.NowUtc));

        // Act
        var dto = await handler.Handle(new CreateWeatherNoteCommand("id", " Bogor ", " Cloudy. "), TestContext.Current.CancellationToken);

        // Assert: exactly one save with the normalized entity
        await _repository.Received(1).AddAsync(Arg.Any<WeatherNote>(), Arg.Any<CancellationToken>());
        Assert.NotNull(persisted);
        Assert.Equal("ID", persisted.CountryCode);
        Assert.Equal("Bogor", persisted.CityName);
        Assert.Equal("Cloudy.", persisted.Note);

        // Assert: the response mirrors what was persisted, including the server-generated ID and UTC time
        Assert.Equal(persisted.Id, dto.Id);
        Assert.Equal(TestData.NowUtc, dto.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, dto.CreatedAtUtc.Kind);
    }

    /// <summary>If persistence fails the handler must not report success.</summary>
    [Fact]
    public async Task Create_RepositoryFails_PropagatesException()
    {
        // Arrange
        _repository.AddAsync(Arg.Any<WeatherNote>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("db down")));
        var handler = new CreateWeatherNoteCommandHandler(_repository, new FixedTimeProvider(TestData.NowUtc));

        // Act + Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(new CreateWeatherNoteCommand("ID", "Bogor", "x"), TestContext.Current.CancellationToken).AsTask());
    }

    /// <summary>Filters are normalized before reaching the repository, and results keep repository order (newest first).</summary>
    [Fact]
    public async Task List_WithFilters_NormalizesAndPreservesOrder()
    {
        // Arrange
        var newer = WeatherNote.Create("ID", "Bogor", "newer", TestData.NowUtc);
        var older = WeatherNote.Create("ID", "Bogor", "older", TestData.NowUtc.AddHours(-1));
        _repository.ListAsync("ID", "Bogor", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<WeatherNote>>([newer, older]));
        var handler = new GetWeatherNotesQueryHandler(_repository);

        // Act
        var result = await handler.Handle(new GetWeatherNotesQuery("id", " Bogor "), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["newer", "older"], result.Select(n => n.Note));
    }

    /// <summary>Absent or blank filters are passed as null, meaning "no filter".</summary>
    [Fact]
    public async Task List_WithoutFilters_PassesNulls()
    {
        // Arrange
        _repository.ListAsync(null, null, Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<WeatherNote>>([]));
        var handler = new GetWeatherNotesQueryHandler(_repository);

        // Act
        var result = await handler.Handle(new GetWeatherNotesQuery(null, "  "), TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result);
        await _repository.Received(1).ListAsync(null, null, Arg.Any<CancellationToken>());
    }

    /// <summary>An existing note is returned through the explicit mapping.</summary>
    [Fact]
    public async Task GetById_Existing_ReturnsDto()
    {
        // Arrange
        var note = WeatherNote.Create("ID", "Bogor", "hello", TestData.NowUtc);
        _repository.GetByIdAsync(note.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<WeatherNote?>(note));
        var handler = new GetWeatherNoteByIdQueryHandler(_repository);

        // Act
        var dto = await handler.Handle(new GetWeatherNoteByIdQuery(note.Id), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(note.Id, dto.Id);
        Assert.Equal("hello", dto.Note);
    }

    /// <summary>A missing note maps to 404.</summary>
    [Fact]
    public async Task GetById_Missing_ThrowsNotFound()
    {
        // Arrange
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<WeatherNote?>(null));
        var handler = new GetWeatherNoteByIdQueryHandler(_repository);

        // Act
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new GetWeatherNoteByIdQuery(Guid.NewGuid()), TestContext.Current.CancellationToken).AsTask());

        // Assert
        Assert.Equal("Weather note", exception.ResourceName);
    }
}
