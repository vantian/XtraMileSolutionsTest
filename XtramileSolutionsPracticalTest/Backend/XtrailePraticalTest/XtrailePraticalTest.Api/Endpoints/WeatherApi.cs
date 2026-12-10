using Mediator;
using XtrailePraticalTest.Api.Extensions;
using XtrailePraticalTest.Application.Features.Weather.DTOs;
using XtrailePraticalTest.Application.Features.Weather.Queries;

namespace XtrailePraticalTest.Api.Endpoints;

public static class WeatherApi {

    public static IEndpointRouteBuilder MapWeatherApi(this IEndpointRouteBuilder app) {
        var group = app.MapGroup("/api/weather").WithTags("Weather");

        group.MapGet("/{cityName}", GetWeatherAsync)
            .WithName("GetWeather")
            .Produces<WeatherDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        return app;
    }

    private static async Task<IResult> GetWeatherAsync(string cityName, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetWeatherQuery(cityName), cancellationToken)).ToHttpResult();
}
