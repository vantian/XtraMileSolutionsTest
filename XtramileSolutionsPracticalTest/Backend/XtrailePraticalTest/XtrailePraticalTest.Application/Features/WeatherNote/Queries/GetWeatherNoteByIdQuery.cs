using Mediator;
using XtrailePraticalTest.Application.Abstractions;
using XtrailePraticalTest.Application.Features.WeatherNote.DTOs;
using XtrailePraticalTest.Application.Features.WeatherNote.Mappers;
using XtrailePraticalTest.Application.Interfaces;

namespace XtrailePraticalTest.Application.Features.WeatherNote.Queries;

public sealed record GetWeatherNoteByIdQuery(Guid Id) : IQuery<Result<WeatherNoteDto>>;

public sealed class GetWeatherNoteByIdQueryHandler(IWeatherNoteRepository weatherNoteRepository)
    : IQueryHandler<GetWeatherNoteByIdQuery, Result<WeatherNoteDto>> {

    public async ValueTask<Result<WeatherNoteDto>> Handle(GetWeatherNoteByIdQuery query, CancellationToken cancellationToken) {
        var weatherNote = await weatherNoteRepository.GetByIdAsync(query.Id, cancellationToken);

        return weatherNote is null
            ? Result<WeatherNoteDto>.NotFound($"Weather note '{query.Id}' was not found.")
            : Result<WeatherNoteDto>.Success(weatherNote.ToDto());
    }
}
