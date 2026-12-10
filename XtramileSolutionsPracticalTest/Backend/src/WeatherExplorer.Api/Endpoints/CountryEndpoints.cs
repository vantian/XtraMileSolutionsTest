using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using WeatherExplorer.Api.Application.Modules.Cities.Dtos;
using WeatherExplorer.Api.Application.Modules.Cities.Queries;
using WeatherExplorer.Api.Application.Modules.Countries.Dtos;
using WeatherExplorer.Api.Application.Modules.Countries.Queries;

namespace WeatherExplorer.Api.Presentation.Endpoints;

/// <summary>
/// Location endpoints (FR-01, FR-02). Endpoints are thin: bind the route, send a Mediator request, return a typed result.
/// Validation and error mapping happen in the pipeline and the global exception handler.
/// </summary>
public static class CountryEndpoints
{
    /// <summary>Maps <c>GET /countries</c> and <c>GET /countries/{countryCode}/cities</c> under the given group.</summary>
    /// <param name="api">The <c>/api</c> route group.</param>
    /// <returns>The group for chaining.</returns>
    public static RouteGroupBuilder MapCountryEndpoints(this RouteGroupBuilder api)
    {
        var countries = api.MapGroup("/countries").WithTags("Countries");

        countries.MapGet("/", GetCountriesAsync)
            .WithName("GetCountries")
            .WithSummary("Lists all available countries, sorted by name.")
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        countries.MapGet("/{countryCode}/cities", GetCitiesAsync)
            .WithName("GetCities")
            .WithSummary("Lists the cities of a country (ISO 3166-1 alpha-2 code), sorted by name.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        return api;
    }

    private static async Task<Ok<IReadOnlyList<CountryDto>>> GetCountriesAsync(ISender sender, CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.Send(new GetCountriesQuery(), cancellationToken));

    private static async Task<Ok<IReadOnlyList<CityDto>>> GetCitiesAsync(string countryCode, ISender sender, CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.Send(new GetCitiesQuery(countryCode), cancellationToken));
}
