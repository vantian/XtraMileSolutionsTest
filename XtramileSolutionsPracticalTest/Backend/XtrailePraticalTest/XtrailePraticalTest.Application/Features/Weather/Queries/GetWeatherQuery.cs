using FluentValidation;
using Mediator;
using XtrailePraticalTest.Application.Abstractions;
using XtrailePraticalTest.Application.Features.Weather.DTOs;
using XtrailePraticalTest.Application.Features.Weather.Mappers;
using XtrailePraticalTest.Application.Interfaces;
using XtrailePraticalTest.Domain.Entities;

namespace XtrailePraticalTest.Application.Features.Weather.Queries;

public sealed record GetWeatherQuery(string CityName) : IQuery<Result<WeatherDto>>;

public sealed class GetWeatherQueryValidator : AbstractValidator<GetWeatherQuery> {

    public GetWeatherQueryValidator() {
        RuleFor(q => q.CityName)
            .NotEmpty()
            .MaximumLength(City.MaxNameLength);
    }
}

public sealed class GetWeatherQueryHandler(IWeatherService weatherService)
    : IQueryHandler<GetWeatherQuery, Result<WeatherDto>> {

    public async ValueTask<Result<WeatherDto>> Handle(GetWeatherQuery query, CancellationToken cancellationToken) {
        var cityName = query.CityName.Trim();

        var observation = await weatherService.GetCurrentWeatherAsync(cityName, cancellationToken);
        if (observation is null) {
            return Result<WeatherDto>.NotFound($"Weather for city '{cityName}' was not found.");
        }

        return Result<WeatherDto>.Success(observation.ToDto());
    }
}
