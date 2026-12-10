using FluentValidation;
using Mediator;
using WeatherExplorer.Api.Application.Common.Validation;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Dtos;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;
using WeatherExplorer.Api.Domain.Entities;
using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.Api.Application.Modules.WeatherNotes.Queries;

/// <summary>Query behind <c>GET /api/weather/notes?countryCode=&amp;cityName=</c> (FR-08). Both filters are optional.</summary>
/// <param name="CountryCode">Optional ISO alpha-2 filter.</param>
/// <param name="CityName">Optional city filter; requires <paramref name="CountryCode"/> because city names are ambiguous across countries.</param>
public sealed record GetWeatherNotesQuery(string? CountryCode, string? CityName) : IQuery<IReadOnlyList<WeatherNoteDto>>;

/// <summary>Validates the optional filters.</summary>
public sealed class GetWeatherNotesQueryValidator : AbstractValidator<GetWeatherNotesQuery>
{
    /// <summary>Configures the rules.</summary>
    public GetWeatherNotesQueryValidator()
    {
        RuleFor(q => q.CountryCode).MustBeCountryCode().When(q => q.CountryCode is not null);
        RuleFor(q => q.CityName).MustBeRequiredText(WeatherNote.MaxCityNameLength).When(q => q.CityName is not null);
        RuleFor(q => q.CountryCode)
            .NotEmpty()
            .When(q => !string.IsNullOrWhiteSpace(q.CityName))
            .WithMessage("'Country Code' is required when filtering by city.");
    }
}

/// <summary>Lists persisted notes newest first, applying normalized location filters.</summary>
/// <param name="repository">Note persistence (no-tracking reads).</param>
public sealed class GetWeatherNotesQueryHandler(IWeatherNoteRepository repository)
    : IQueryHandler<GetWeatherNotesQuery, IReadOnlyList<WeatherNoteDto>>
{
    /// <summary>Executes the query.</summary>
    /// <param name="query">Validated query.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Matching notes, newest first.</returns>
    public async ValueTask<IReadOnlyList<WeatherNoteDto>> Handle(GetWeatherNotesQuery query, CancellationToken cancellationToken)
    {
        var countryCode = query.CountryCode is null ? null : CountryCode.Create(query.CountryCode).Value;
        var cityName = string.IsNullOrWhiteSpace(query.CityName) ? null : query.CityName.Trim();

        var notes = await repository.ListAsync(countryCode, cityName, cancellationToken);
        return notes.Select(WeatherNoteDto.FromEntity).ToList();
    }
}
