using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WeatherExplorer.Api.Infrastructure.Persistence;
using WeatherExplorer.IntegrationTests.Infrastructure;

namespace WeatherExplorer.IntegrationTests;

/// <summary>
/// Weather note endpoints end to end with real SQLite in-memory persistence. Each test owns its factory and therefore
/// its own database. Persistence is verified both over HTTP and directly through a fresh DbContext.
/// </summary>
public sealed class WeatherNoteEndpointsTests
{
    private static readonly object ValidNote = new { countryCode = "id", cityName = " Bogor ", note = "Cloudy weather, suitable for outdoor activities." };

    /// <summary>POST returns 201 with the ID and a relative Location that resolves to the stored note.</summary>
    [Fact]
    public async Task Create_Returns201WithLocation_AndNoteIsRetrievable()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var created = await client.PostAsJsonAsync("/api/weather/notes", ValidNote, ct);

        // Assert: 201 contract
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await ProblemAssert.JsonAsync(created);
        var id = body.GetProperty("id").GetGuid();
        Assert.Equal($"/api/weather/notes/{id}", created.Headers.Location?.OriginalString);
        Assert.Equal("ID", body.GetProperty("countryCode").GetString());
        Assert.Equal("Bogor", body.GetProperty("cityName").GetString());
        Assert.EndsWith("Z", body.GetProperty("createdAtUtc").GetString(), StringComparison.Ordinal);

        // Assert: following Location returns the same note
        using var fetched = await client.GetAsync(created.Headers.Location, ct);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        var stored = await ProblemAssert.JsonAsync(fetched);
        Assert.Equal(id, stored.GetProperty("id").GetGuid());
        Assert.Equal("Cloudy weather, suitable for outdoor activities.", stored.GetProperty("note").GetString());
    }

    /// <summary>The 201 is only sent after commit: a brand-new DbContext (own connection) sees the row.</summary>
    [Fact]
    public async Task Create_PersistsBeforeResponding_VerifiedWithFreshDbContext()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var created = await client.PostAsJsonAsync("/api/weather/notes", ValidNote, ct);
        var id = (await ProblemAssert.JsonAsync(created)).GetProperty("id").GetGuid();

        // Assert
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WeatherExplorerDbContext>();
        var row = await db.WeatherNotes.AsNoTracking().SingleAsync(n => n.Id == id, ct);
        Assert.Equal("ID", row.CountryCode);
        Assert.Equal("Bogor", row.CityName);
    }

    /// <summary>The list endpoint filters by location (city case-insensitive) and orders newest first.</summary>
    [Fact]
    public async Task List_FiltersAndOrdersNewestFirst()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        foreach (var (city, note) in new[] { ("Bogor", "first"), ("Jakarta", "other city"), ("Bogor", "second") })
        {
            using var r = await client.PostAsJsonAsync("/api/weather/notes", new { countryCode = "ID", cityName = city, note }, ct);
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        }

        // Act
        using var bogor = await client.GetAsync("/api/weather/notes?countryCode=id&cityName=BOGOR", ct);
        using var all = await client.GetAsync("/api/weather/notes", ct);

        // Assert
        Assert.Equal(["second", "first"], (await ProblemAssert.JsonAsync(bogor)).EnumerateArray().Select(n => n.GetProperty("note").GetString()));
        Assert.Equal(3, (await ProblemAssert.JsonAsync(all)).GetArrayLength());
    }

    /// <summary>Each invalid payload yields 400 with errors keyed by the JSON field names.</summary>
    [Theory]
    [InlineData("{}", new[] { "cityName", "countryCode", "note" })]
    [InlineData("""{"countryCode":"IDN","cityName":"Bogor","note":"x"}""", new[] { "countryCode" })]
    [InlineData("""{"countryCode":"ID","cityName":"   ","note":"x"}""", new[] { "cityName" })]
    [InlineData("""{"countryCode":"ID","cityName":"Boston","note":"wrong country"}""", new[] { "cityName" })]
    [InlineData("""{"countryCode":"FR","cityName":"Paris","note":"unknown country"}""", new[] { "countryCode" })]
    public async Task Create_InvalidPayload_Returns400(string json, string[] fields)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.PostAsync(
            "/api/weather/notes", new StringContent(json, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsValidationProblemAsync(response, fields);
    }

    /// <summary>Length limits: city 150, note 1000.</summary>
    [Fact]
    public async Task Create_TooLong_Returns400()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/weather/notes",
            new { countryCode = "ID", cityName = new string('c', 151), note = new string('n', 1001) },
            TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsValidationProblemAsync(response, "cityName", "note");
    }

    /// <summary>Unreadable requests (malformed JSON, wrong content type) get ProblemDetails, not empty 400s.</summary>
    [Theory]
    [InlineData("""{"countryCode":"ID",""", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("countryCode=ID", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task Create_UnreadableRequest_ReturnsProblem(string content, string mediaType, HttpStatusCode expected)
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.PostAsync(
            "/api/weather/notes", new StringContent(content, Encoding.UTF8, mediaType), TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.IsProblemAsync(response, expected);
    }

    /// <summary>Unknown IDs are 404; a city filter without a country is 400; nothing is stored after a rejected POST.</summary>
    [Fact]
    public async Task Queries_NotFoundAndFilterValidation()
    {
        // Arrange
        await using var factory = new WeatherApiFactory();
        using var client = factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;
        using var rejected = await client.PostAsJsonAsync("/api/weather/notes", new { countryCode = "ID", cityName = "Bogor", note = "" }, ct);

        // Act
        using var missing = await client.GetAsync($"/api/weather/notes/{Guid.CreateVersion7()}", ct);
        using var cityOnly = await client.GetAsync("/api/weather/notes?cityName=Bogor", ct);
        using var all = await client.GetAsync("/api/weather/notes", ct);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        await ProblemAssert.IsProblemAsync(missing, HttpStatusCode.NotFound);
        await ProblemAssert.IsValidationProblemAsync(cityOnly, "countryCode");
        Assert.Equal(0, (await ProblemAssert.JsonAsync(all)).GetArrayLength());
    }
}
