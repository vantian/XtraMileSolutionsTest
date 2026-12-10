using NSubstitute;
using WeatherExplorer.Api.Application.Modules.Cities.Queries;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Application.Modules.Weather.Queries;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Commands;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Queries;

namespace WeatherExplorer.UnitTests.Application;

/// <summary>
/// FluentValidation rules for every request. Each case asserts the property that fails, because the
/// API returns those names as keys in the ProblemDetails <c>errors</c> dictionary.
/// </summary>
public sealed class ValidatorTests
{
    private static readonly string LongCity = new('c', 151);
    private static readonly string LongNote = new('n', 1001);

    /// <summary>Country code format for the cities query.</summary>
    [Theory]
    [InlineData("ID", true)]
    [InlineData("id", true)]
    [InlineData("I", false)]
    [InlineData("IDN", false)]
    [InlineData("12", false)]
    [InlineData("", false)]
    public async Task GetCities_CountryCode(string code, bool expectedValid)
    {
        // Act
        var result = await new GetCitiesQueryValidator().ValidateAsync(new GetCitiesQuery(code), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expectedValid, result.IsValid);
    }

    /// <summary>Weather query requires a non-blank, bounded city and a valid country code.</summary>
    [Theory]
    [InlineData("Bogor", "ID", null)]
    [InlineData("   ", "ID", "CityName")]
    [InlineData("Bogor", "", "CountryCode")]
    [InlineData("Bogor", "INA", "CountryCode")]
    public async Task GetWeather_Rules(string city, string country, string? expectedInvalidProperty)
    {
        // Act
        var result = await new GetWeatherQueryValidator().ValidateAsync(new GetWeatherQuery(city, country), TestContext.Current.CancellationToken);

        // Assert
        AssertInvalidProperty(result, expectedInvalidProperty);
    }

    /// <summary>City longer than 150 characters is rejected.</summary>
    [Fact]
    public async Task GetWeather_CityTooLong_IsInvalid()
    {
        // Act
        var result = await new GetWeatherQueryValidator().ValidateAsync(new GetWeatherQuery(LongCity, "ID"), TestContext.Current.CancellationToken);

        // Assert
        AssertInvalidProperty(result, "CityName");
    }

    /// <summary>Shape rules for note creation, including the location existence checks against the provider.</summary>
    [Theory]
    [InlineData("ID", "Bogor", "Nice day", null)]
    [InlineData(" id ", " bogor ", "Nice day", null)]  // normalization + case-insensitive city match
    [InlineData("", "Bogor", "Nice day", "CountryCode")]
    [InlineData("ID", "", "Nice day", "CityName")]
    [InlineData("ID", "Bogor", "   ", "Note")]
    [InlineData("FR", "Paris", "Nice day", "CountryCode")] // country unknown to the provider
    [InlineData("ID", "Boston", "Nice day", "CityName")]   // city belongs to another country
    public async Task CreateNote_Rules(string country, string city, string note, string? expectedInvalidProperty)
    {
        // Arrange
        var validator = new CreateWeatherNoteCommandValidator(TestData.CountryService());

        // Act
        var result = await validator.ValidateAsync(new CreateWeatherNoteCommand(country, city, note), TestContext.Current.CancellationToken);

        // Assert
        AssertInvalidProperty(result, expectedInvalidProperty);
    }

    /// <summary>Length limits mirror the Domain constants.</summary>
    [Fact]
    public async Task CreateNote_TooLong_ReportsBothFields()
    {
        // Arrange
        var validator = new CreateWeatherNoteCommandValidator(TestData.CountryService());

        // Act
        var result = await validator.ValidateAsync(new CreateWeatherNoteCommand("ID", LongCity, LongNote), TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(result.Errors, e => e.PropertyName == "CityName");
        Assert.Contains(result.Errors, e => e.PropertyName == "Note");
    }

    /// <summary>When the shape is already invalid, the provider is not called — no wasted upstream requests.</summary>
    [Fact]
    public async Task CreateNote_InvalidShape_SkipsProviderLookup()
    {
        // Arrange
        var countryService = Substitute.For<ICountryService>();
        var validator = new CreateWeatherNoteCommandValidator(countryService);

        // Act
        await validator.ValidateAsync(new CreateWeatherNoteCommand("ID", "Bogor", ""), TestContext.Current.CancellationToken);

        // Assert
        await countryService.DidNotReceive().GetCitiesAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Note list filters are optional, but a city filter needs a country.</summary>
    [Theory]
    [InlineData(null, null, null)]
    [InlineData("ID", null, null)]
    [InlineData("ID", "Bogor", null)]
    [InlineData(null, "Bogor", "CountryCode")]
    [InlineData("IDN", null, "CountryCode")]
    public async Task ListNotes_Rules(string? country, string? city, string? expectedInvalidProperty)
    {
        // Act
        var result = await new GetWeatherNotesQueryValidator().ValidateAsync(new GetWeatherNotesQuery(country, city), TestContext.Current.CancellationToken);

        // Assert
        AssertInvalidProperty(result, expectedInvalidProperty);
    }

    /// <summary>The empty GUID can never be a server-generated ID.</summary>
    [Fact]
    public async Task GetNoteById_EmptyGuid_IsInvalid()
    {
        // Act
        var result = await new GetWeatherNoteByIdQueryValidator().ValidateAsync(new GetWeatherNoteByIdQuery(Guid.Empty), TestContext.Current.CancellationToken);

        // Assert
        AssertInvalidProperty(result, "Id");
    }

    /// <summary>Asserts validity, or that the named property is among the failures.</summary>
    private static void AssertInvalidProperty(FluentValidation.Results.ValidationResult result, string? expectedInvalidProperty)
    {
        if (expectedInvalidProperty is null)
        {
            Assert.True(result.IsValid, string.Join("; ", result.Errors));
            return;
        }

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == expectedInvalidProperty);
    }
}
