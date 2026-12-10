using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using WeatherExplorer.Api.Application.Modules.Weather.Dtos;
using WeatherExplorer.Api.Application.Modules.Weather.Queries;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Commands;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Dtos;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Queries;

namespace WeatherExplorer.Api.Presentation.Endpoints;

/// <summary>
/// Weather and weather-note endpoints (FR-03, FR-06–FR-08). The literal <c>/weather/notes</c> segment takes routing
/// precedence over the <c>/weather/{cityName}</c> parameter, so both coexist under <c>/api/weather</c>.
/// </summary>
public static class WeatherEndpoints
{
    private const string GetNoteByIdRouteName = "GetWeatherNoteById";

    /// <summary>Maps the weather and notes routes under the given group.</summary>
    /// <param name="api">The <c>/api</c> route group.</param>
    /// <returns>The group for chaining.</returns>
    public static RouteGroupBuilder MapWeatherEndpoints(this RouteGroupBuilder api)
    {
        var weather = api.MapGroup("/weather");

        weather.MapGet("/{cityName}", GetWeatherAsync)
            .WithTags("Weather")
            .WithName("GetWeather")
            .WithSummary("Current weather for a city. countryCode (ISO alpha-2) is required to disambiguate city names.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        var notes = weather.MapGroup("/notes").WithTags("Weather notes");

        notes.MapPost("/", CreateNoteAsync)
            .WithName("CreateWeatherNote")
            .WithSummary("Saves a note for a city. Returns 201 with the new ID and a Location header.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        notes.MapGet("/", ListNotesAsync)
            .WithName("ListWeatherNotes")
            .WithSummary("Lists saved notes newest first, optionally filtered by countryCode and cityName.")
            .ProducesValidationProblem();

        notes.MapGet("/{id:guid}", GetNoteByIdAsync)
            .WithName(GetNoteByIdRouteName)
            .WithSummary("Gets a saved note by ID.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }

    /// <summary>A missing <c>countryCode</c> is passed as empty so the validator reports it as a 400 field error.</summary>
    private static async Task<Ok<WeatherDto>> GetWeatherAsync(
        string cityName,
        [FromQuery] string? countryCode,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.Send(new GetWeatherQuery(cityName, countryCode ?? string.Empty), cancellationToken));

    /// <summary>
    /// The command returns only after the note is committed, so 201 always refers to persisted data.
    /// <c>Location</c> is a relative path generated from the named route: behind a TLS-terminating ingress an absolute URL
    /// would be built from the internal <c>http</c> scheme, whereas a relative path resolves against the URL the client used.
    /// </summary>
    private static async Task<Created<WeatherNoteDto>> CreateNoteAsync(
        CreateWeatherNoteRequest request,
        ISender sender,
        LinkGenerator links,
        CancellationToken cancellationToken)
    {
        var note = await sender.Send(
            new CreateWeatherNoteCommand(request.CountryCode ?? string.Empty, request.CityName ?? string.Empty, request.Note ?? string.Empty),
            cancellationToken);

        return TypedResults.Created(links.GetPathByName(GetNoteByIdRouteName, new { id = note.Id }), note);
    }

    private static async Task<Ok<IReadOnlyList<WeatherNoteDto>>> ListNotesAsync(
        [FromQuery] string? countryCode,
        [FromQuery] string? cityName,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.Send(new GetWeatherNotesQuery(countryCode, cityName), cancellationToken));

    private static async Task<Ok<WeatherNoteDto>> GetNoteByIdAsync(Guid id, ISender sender, CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.Send(new GetWeatherNoteByIdQuery(id), cancellationToken));
}

/// <summary>
/// JSON body of <c>POST /api/weather/notes</c>, e.g.
/// <c>{"countryCode":"ID","cityName":"Bogor","note":"Cloudy weather, suitable for outdoor activities."}</c>.
/// Fields are nullable so a missing field becomes a field-level validation error rather than a binding failure.
/// </summary>
/// <param name="CountryCode">ISO alpha-2 country code.</param>
/// <param name="CityName">City name.</param>
/// <param name="Note">Note text.</param>
public sealed record CreateWeatherNoteRequest(string? CountryCode, string? CityName, string? Note);
