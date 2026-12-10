using Mediator;
using XtrailePraticalTest.Api.Extensions;
using XtrailePraticalTest.Application.Features.Country.DTOs;
using XtrailePraticalTest.Application.Features.Country.Queries;

namespace XtrailePraticalTest.Api.Endpoints;

public static class CountryApi {

    public static IEndpointRouteBuilder MapCountryApi(this IEndpointRouteBuilder app) {
        var group = app.MapGroup("/api/countries").WithTags("Countries");

        group.MapGet("/", GetCountriesAsync)
            .WithName("GetCountries")
            .Produces<IReadOnlyList<CountryDto>>();

        group.MapGet("/{countryCode}/cities", GetCitiesByCountryAsync)
            .WithName("GetCitiesByCountry")
            .Produces<IReadOnlyList<CityDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> GetCountriesAsync(ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetCountriesQuery(), cancellationToken)).ToHttpResult();

    private static async Task<IResult> GetCitiesByCountryAsync(string countryCode, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetCitiesByCountryQuery(countryCode), cancellationToken)).ToHttpResult();
}
