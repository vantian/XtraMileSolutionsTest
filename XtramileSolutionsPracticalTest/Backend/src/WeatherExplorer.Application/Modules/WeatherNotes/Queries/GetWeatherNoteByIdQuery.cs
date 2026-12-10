using FluentValidation;
using Mediator;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Dtos;
using WeatherExplorer.Api.Application.Modules.WeatherNotes.Repositories;

namespace WeatherExplorer.Api.Application.Modules.WeatherNotes.Queries;

/// <summary>Query behind <c>GET /api/weather/notes/{id}</c>; the target of the 201 <c>Location</c> header (FR-08).</summary>
/// <param name="Id">Note identifier.</param>
public sealed record GetWeatherNoteByIdQuery(Guid Id) : IQuery<WeatherNoteDto>;

/// <summary>Rejects the empty GUID, which can never identify a server-generated note.</summary>
public sealed class GetWeatherNoteByIdQueryValidator : AbstractValidator<GetWeatherNoteByIdQuery>
{
    /// <summary>Configures the rules.</summary>
    public GetWeatherNoteByIdQueryValidator() => RuleFor(q => q.Id).NotEmpty();
}

/// <summary>Loads a single note or raises <see cref="NotFoundException"/> (HTTP 404).</summary>
/// <param name="repository">Note persistence (no-tracking reads).</param>
public sealed class GetWeatherNoteByIdQueryHandler(IWeatherNoteRepository repository)
    : IQueryHandler<GetWeatherNoteByIdQuery, WeatherNoteDto>
{
    /// <summary>Executes the query.</summary>
    /// <param name="query">Validated query.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>The note.</returns>
    /// <exception cref="NotFoundException">No note has the given ID.</exception>
    public async ValueTask<WeatherNoteDto> Handle(GetWeatherNoteByIdQuery query, CancellationToken cancellationToken)
    {
        var note = await repository.GetByIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException("Weather note", query.Id);
        return WeatherNoteDto.FromEntity(note);
    }
}
