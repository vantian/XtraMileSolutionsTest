using FluentValidation;
using Mediator;
using XtrailePraticalTest.Application.Abstractions;
using XtrailePraticalTest.Application.Features.WeatherNote.DTOs;
using XtrailePraticalTest.Application.Features.WeatherNote.Mappers;
using XtrailePraticalTest.Application.Interfaces;
using WeatherNoteEntity = XtrailePraticalTest.Domain.Entities.WeatherNote;

namespace XtrailePraticalTest.Application.Features.WeatherNote.Commands;

public sealed record CreateWeatherNoteCommand(Guid CityId, string Note) : ICommand<Result<WeatherNoteDto>>;

public sealed class CreateWeatherNoteCommandValidator : AbstractValidator<CreateWeatherNoteCommand> {

    public CreateWeatherNoteCommandValidator() {
        RuleFor(c => c.CityId).NotEmpty();
        RuleFor(c => c.Note).NotEmpty().MaximumLength(WeatherNoteEntity.MaxNoteLength);
    }
}

public sealed class CreateWeatherNoteCommandHandler(
    ICountryRepository countryRepository,
    IWeatherNoteRepository weatherNoteRepository,
    TimeProvider timeProvider) : ICommandHandler<CreateWeatherNoteCommand, Result<WeatherNoteDto>> {

    public async ValueTask<Result<WeatherNoteDto>> Handle(CreateWeatherNoteCommand command, CancellationToken cancellationToken) {
        var city = await countryRepository.GetCityByIdAsync(command.CityId, cancellationToken);
        if (city is null) {
            return Result<WeatherNoteDto>.NotFound($"City '{command.CityId}' was not found.");
        }

        var weatherNote = WeatherNoteEntity.Create(city.Id, command.Note, timeProvider.GetUtcNow().UtcDateTime);
        await weatherNoteRepository.AddAsync(weatherNote, cancellationToken);

        return Result<WeatherNoteDto>.Success(weatherNote.ToDto());
    }
}
