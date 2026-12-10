using FluentValidation;
using Mediator;
using XtrailePraticalTest.Application.Abstractions;
using XtrailePraticalTest.Application.Features.WeatherNote.DTOs;
using XtrailePraticalTest.Application.Features.WeatherNote.Mappers;
using XtrailePraticalTest.Application.Interfaces;

namespace XtrailePraticalTest.Application.Features.WeatherNote.Queries;

public sealed record GetWeatherNotesByCityQuery(Guid CityId) : IQuery<Result<IReadOnlyList<WeatherNoteDto>>>;

public sealed class GetWeatherNotesByCityQueryValidator : AbstractValidator<GetWeatherNotesByCityQuery> {

    public GetWeatherNotesByCityQueryValidator() {
        RuleFor(q => q.CityId).NotEmpty();
    }
}

public sealed class GetWeatherNotesByCityQueryHandler(
    ICountryRepository countryRepository,
    IWeatherNoteRepository weatherNoteRepository) : IQueryHandler<GetWeatherNotesByCityQuery, Result<IReadOnlyList<WeatherNoteDto>>> {

    public async ValueTask<Result<IReadOnlyList<WeatherNoteDto>>> Handle(GetWeatherNotesByCityQuery query, CancellationToken cancellationToken) {
        var city = await countryRepository.GetCityByIdAsync(query.CityId, cancellationToken);
        if (city is null) {
            return Result<IReadOnlyList<WeatherNoteDto>>.NotFound($"City '{query.CityId}' was not found.");
        }

        var weatherNotes = await weatherNoteRepository.GetByCityIdAsync(city.Id, cancellationToken);

        return Result<IReadOnlyList<WeatherNoteDto>>.Success(weatherNotes.Select(n => n.ToDto()).ToList());
    }
}
