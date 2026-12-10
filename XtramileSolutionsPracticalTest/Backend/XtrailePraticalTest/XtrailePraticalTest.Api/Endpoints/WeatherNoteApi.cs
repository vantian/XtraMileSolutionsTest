using Mediator;
using XtrailePraticalTest.Api.Extensions;
using XtrailePraticalTest.Application.Features.WeatherNote.Commands;
using XtrailePraticalTest.Application.Features.WeatherNote.DTOs;
using XtrailePraticalTest.Application.Features.WeatherNote.Queries;

namespace XtrailePraticalTest.Api.Endpoints;

public static class WeatherNoteApi {

    public static IEndpointRouteBuilder MapWeatherNoteApi(this IEndpointRouteBuilder app) {
        var group = app.MapGroup("/api/weather/notes").WithTags("Weather Notes");

        group.MapPost("/", CreateWeatherNoteAsync)
            .WithName("CreateWeatherNote")
            .Produces<WeatherNoteDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}", GetWeatherNoteByIdAsync)
            .WithName("GetWeatherNoteById")
            .Produces<WeatherNoteDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/", GetWeatherNotesByCityAsync)
            .WithName("GetWeatherNotesByCity")
            .Produces<IReadOnlyList<WeatherNoteDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> CreateWeatherNoteAsync(CreateWeatherNoteCommand command, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(command, cancellationToken)).ToCreatedHttpResult(note => $"/api/weather/notes/{note.Id}");

    private static async Task<IResult> GetWeatherNoteByIdAsync(Guid id, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetWeatherNoteByIdQuery(id), cancellationToken)).ToHttpResult();

    private static async Task<IResult> GetWeatherNotesByCityAsync(Guid cityId, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetWeatherNotesByCityQuery(cityId), cancellationToken)).ToHttpResult();
}
