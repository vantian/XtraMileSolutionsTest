using NSubstitute;
using XtrailePraticalTest.Application.Features.Weather.Models;
using XtrailePraticalTest.Application.Features.Weather.Queries;
using XtrailePraticalTest.Application.Interfaces;

namespace XtrailePraticalTest.Tests.Application;

public sealed class GetWeatherQueryHandlerTests {

    [Fact]
    public async Task Handle_ConvertsFahrenheitToCelsius() {
        var weatherService = Substitute.For<IWeatherService>();
        weatherService.GetCurrentWeatherAsync("Jakarta", Arg.Any<CancellationToken>())
            .Returns(new WeatherObservation("Jakarta", "ID", DateTime.UtcNow, 86, 70, 1009, 10000, 6.9, 225, "Clouds", "broken clouds"));
        var handler = new GetWeatherQueryHandler(weatherService);

        var result = await handler.Handle(new GetWeatherQuery("Jakarta"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(86, result.Data!.TemperatureFahrenheit);
        Assert.Equal(30, result.Data.TemperatureCelsius);
        Assert.Equal("SW", result.Data.WindDirection);
    }

    [Fact]
    public async Task Handle_UnknownCity_ReturnsNotFound() {
        var weatherService = Substitute.For<IWeatherService>();
        weatherService.GetCurrentWeatherAsync("Atlantis", Arg.Any<CancellationToken>()).Returns((WeatherObservation?)null);
        var handler = new GetWeatherQueryHandler(weatherService);

        var result = await handler.Handle(new GetWeatherQuery("Atlantis"), TestContext.Current.CancellationToken);

        Assert.Equal(404, result.StatusCode);
    }
}
