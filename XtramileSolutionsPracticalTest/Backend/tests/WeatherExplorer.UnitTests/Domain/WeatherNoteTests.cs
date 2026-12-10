using WeatherExplorer.Api.Domain.Entities;
using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.UnitTests.Domain;

/// <summary>
/// WeatherNote factory invariants: normalization, identifier generation and rejection of invalid input.
/// </summary>
public sealed class WeatherNoteTests
{
    private static readonly DateTime FixedUtc = new(2026, 12, 10, 8, 30, 0, DateTimeKind.Utc);

    /// <summary>Input is trimmed, the country upper-cased, and the server values (ID, UTC time) are assigned.</summary>
    [Fact]
    public void Create_ValidInput_NormalizesAndAssignsServerValues()
    {
        // Act
        var note = WeatherNote.Create(" id ", "  Bogor ", "  Cloudy weather.  ", FixedUtc);

        // Assert
        Assert.Equal("ID", note.CountryCode);
        Assert.Equal("Bogor", note.CityName);
        Assert.Equal("Cloudy weather.", note.Note);
        Assert.Equal(FixedUtc, note.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, note.CreatedAtUtc.Kind);
        Assert.NotEqual(Guid.Empty, note.Id);
        Assert.Equal(7, note.Id.Version); // time-ordered GUID v7
    }

    /// <summary>Two notes created at the same instant still receive distinct identifiers.</summary>
    [Fact]
    public void Create_CalledTwice_GeneratesDistinctIds()
    {
        // Act
        var first = WeatherNote.Create("ID", "Bogor", "a", FixedUtc);
        var second = WeatherNote.Create("ID", "Bogor", "b", FixedUtc);

        // Assert
        Assert.NotEqual(first.Id, second.Id);
    }

    /// <summary>Values exactly at the maximum lengths are accepted.</summary>
    [Fact]
    public void Create_MaximumLengths_Succeeds()
    {
        // Arrange
        var city = new string('c', WeatherNote.MaxCityNameLength);
        var text = new string('n', WeatherNote.MaxNoteLength);

        // Act
        var note = WeatherNote.Create("ID", city, text, FixedUtc);

        // Assert
        Assert.Equal(WeatherNote.MaxCityNameLength, note.CityName.Length);
        Assert.Equal(WeatherNote.MaxNoteLength, note.Note.Length);
    }

    /// <summary>Each invariant violation is rejected with an <see cref="ArgumentException"/> naming the offending parameter.</summary>
    [Theory]
    [InlineData("I", "Bogor", "note", "value")]          // country too short
    [InlineData("IDN", "Bogor", "note", "value")]        // alpha-3 is not accepted
    [InlineData("1D", "Bogor", "note", "value")]         // digits are not letters
    [InlineData("ID", "   ", "note", "cityName")]        // whitespace-only city
    [InlineData("ID", "Bogor", "", "note")]              // empty note
    public void Create_InvalidInput_Throws(string country, string city, string text, string expectedParameter)
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() => WeatherNote.Create(country, city, text, FixedUtc));

        // Assert
        Assert.Equal(expectedParameter, exception.ParamName);
    }

    /// <summary>One character over each limit is rejected.</summary>
    [Fact]
    public void Create_OverMaximumLengths_Throws()
    {
        // Arrange
        var longCity = new string('c', WeatherNote.MaxCityNameLength + 1);
        var longNote = new string('n', WeatherNote.MaxNoteLength + 1);

        // Act + Assert
        Assert.Throws<ArgumentException>(() => WeatherNote.Create("ID", longCity, "note", FixedUtc));
        Assert.Throws<ArgumentException>(() => WeatherNote.Create("ID", "Bogor", longNote, FixedUtc));
    }

    /// <summary>Local or unspecified timestamps would be ambiguous once persisted, so only UTC is allowed.</summary>
    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_NonUtcTimestamp_Throws(DateTimeKind kind)
    {
        // Arrange
        var timestamp = DateTime.SpecifyKind(FixedUtc, kind);

        // Act
        var exception = Assert.Throws<ArgumentException>(() => WeatherNote.Create("ID", "Bogor", "note", timestamp));

        // Assert
        Assert.Equal("createdAtUtc", exception.ParamName);
    }

    /// <summary>The value object accepts and normalizes valid codes and rejects everything else, including non-ASCII letters.</summary>
    [Theory]
    [InlineData("id", true, "ID")]
    [InlineData(" Us ", true, "US")]
    [InlineData("", false, null)]
    [InlineData(null, false, null)]
    [InlineData("ÄB", false, null)]
    [InlineData("A ", false, null)]
    public void CountryCode_TryCreate_ValidatesAndNormalizes(string? input, bool expectedValid, string? expectedValue)
    {
        // Act
        var valid = CountryCode.TryCreate(input, out var code);

        // Assert
        Assert.Equal(expectedValid, valid);
        if (expectedValid)
        {
            Assert.Equal(expectedValue, code.Value);
        }
    }
}
