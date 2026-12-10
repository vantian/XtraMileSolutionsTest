using System.Net;
using System.Net.Http.Json;
using XtrailePraticalTest.Application.Features.Country.DTOs;
using XtrailePraticalTest.Application.Features.Weather.DTOs;
using XtrailePraticalTest.Application.Features.WeatherNote.DTOs;

namespace XtrailePraticalTest.Tests.Api;

public sealed class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory> {

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetCountries_ReturnsOnlySeededCountries() {
        var countries = await _client.GetFromJsonAsync<List<CountryDto>>("/api/countries", TestContext.Current.CancellationToken);

        Assert.Equal(["AUS", "IDN"], countries!.Select(c => c.Code));
    }

    [Fact]
    public async Task GetWeather_ReturnsFahrenheitAndCelsius() {
        var weather = await _client.GetFromJsonAsync<WeatherDto>("/api/weather/Jakarta", TestContext.Current.CancellationToken);

        Assert.Equal("Jakarta", weather!.City);
        Assert.Equal(86, weather.TemperatureFahrenheit);
        Assert.Equal(30, weather.TemperatureCelsius);
    }

    [Fact]
    public async Task CreateWeatherNote_Returns201AndCanBeReadBack() {
        var cancellationToken = TestContext.Current.CancellationToken;
        var cities = await _client.GetFromJsonAsync<List<CityDto>>("/api/countries/IDN/cities", cancellationToken);
        var cityId = cities!.First().Id;

        var response = await _client.PostAsJsonAsync("/api/weather/notes", new { cityId, note = "Heavy rain" }, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var saved = await _client.GetFromJsonAsync<WeatherNoteDto>(response.Headers.Location, cancellationToken);
        Assert.Equal(cityId, saved!.CityId);
        Assert.Equal("Heavy rain", saved.Note);
    }

    [Fact]
    public async Task CreateWeatherNote_EmptyNote_Returns400() {
        var response = await _client.PostAsJsonAsync(
            "/api/weather/notes", new { cityId = Guid.NewGuid(), note = "" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
