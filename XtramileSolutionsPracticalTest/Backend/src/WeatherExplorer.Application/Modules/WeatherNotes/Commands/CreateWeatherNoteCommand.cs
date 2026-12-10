using FluentValidation;
using Mediator;
using WeatherExplorer.Api.Application.Common.Validation;
using WeatherExplorer.Api.Application.Modules.Countries.Services;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Dtos;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;
using WeatherExplorer.Api.Domain.Entities;
using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.Api.Application.Modules.WeatherNotes.Commands;

/// <summary>Command behind <c>POST /api/weather/notes</c> (FR-06/FR-07). Server assigns ID and timestamp.</summary>
/// <param name="CountryCode">ISO alpha-2 code; case-insensitive.</param>
/// <param name="CityName">City the note refers to.</param>
/// <param name="Note">Free-text note.</param>
public sealed record CreateWeatherNoteCommand(string CountryCode, string CityName, string Note) : ICommand<WeatherNoteDto>;

/// <summary>
/// Validates shape first (country format, required/max-length text), then — only if the shape is valid, to avoid
/// needless provider calls — checks through <see cref="ICountryService"/> that the country exists and the city
/// belongs to it. Location failures are reported as field errors (HTTP 400) on the offending property.
/// </summary>
public sealed class CreateWeatherNoteCommandValidator : AbstractValidator<CreateWeatherNoteCommand>
{
    /// <summary>Configures the rules.</summary>
    /// <param name="countryService">Location provider used for the existence check.</param>
    public CreateWeatherNoteCommandValidator(ICountryService countryService)
    {
        RuleFor(c => c.CountryCode).MustBeCountryCode();
        RuleFor(c => c.CityName).MustBeRequiredText(WeatherNote.MaxCityNameLength);
        RuleFor(c => c.Note).MustBeRequiredText(WeatherNote.MaxNoteLength);

        RuleFor(c => c.CityName)
            .CustomAsync(async (cityName, context, cancellationToken) =>
            {
                var countryCode = CountryCode.Create(context.InstanceToValidate.CountryCode).Value;
                var cities = await countryService.GetCitiesAsync(countryCode, cancellationToken);
                if (cities is null)
                {
                    context.AddFailure(nameof(CreateWeatherNoteCommand.CountryCode), $"Country '{countryCode}' is not available.");
                    return;
                }

                var trimmed = cityName.Trim();
                if (!cities.Any(c => string.Equals(c?.Trim(), trimmed, StringComparison.OrdinalIgnoreCase)))
                {
                    context.AddFailure(nameof(CreateWeatherNoteCommand.CityName), $"City '{trimmed}' is not available for country '{countryCode}'.");
                }
            })
            .When(HasValidShape);
    }

    /// <summary>True when the synchronous rules above would all pass, so the provider lookup is worth doing.</summary>
    private static bool HasValidShape(CreateWeatherNoteCommand command) =>
        CountryCode.TryCreate(command.CountryCode, out _)
        && IsValidText(command.CityName, WeatherNote.MaxCityNameLength)
        && IsValidText(command.Note, WeatherNote.MaxNoteLength);

    private static bool IsValidText(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= maxLength;
}

/// <summary>
/// Creates the note through the Domain factory (normalization + invariants), stamps it with the current UTC time,
/// persists it (the repository commits before returning) and returns the stored representation including its ID.
/// </summary>
/// <param name="repository">Note persistence.</param>
/// <param name="timeProvider">Clock abstraction so tests can pin the timestamp.</param>
public sealed class CreateWeatherNoteCommandHandler(IWeatherNoteRepository repository, TimeProvider timeProvider)
    : ICommandHandler<CreateWeatherNoteCommand, WeatherNoteDto>
{
    /// <summary>Executes the command.</summary>
    /// <param name="command">Validated command.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>The persisted note.</returns>
    public async ValueTask<WeatherNoteDto> Handle(CreateWeatherNoteCommand command, CancellationToken cancellationToken)
    {
        var note = WeatherNote.Create(command.CountryCode, command.CityName, command.Note, timeProvider.GetUtcNow().UtcDateTime);
        await repository.AddAsync(note, cancellationToken);
        return WeatherNoteDto.FromEntity(note);
    }
}
