using WeatherExplorer.Api.Domain.Entities;

namespace WeatherExplorer.Api.Application.Modules.WeatherNotes.Dtos;

/// <summary>A persisted weather note as returned by the notes endpoints. Never exposes the EF entity itself.</summary>
/// <param name="Id">Server-generated identifier.</param>
/// <param name="CountryCode">Uppercase ISO alpha-2 code.</param>
/// <param name="CityName">City name.</param>
/// <param name="Note">Note text.</param>
/// <param name="CreatedAtUtc">Creation time (UTC).</param>
public sealed record WeatherNoteDto(Guid Id, string CountryCode, string CityName, string Note, DateTime CreatedAtUtc)
{
    /// <summary>Explicit entity-to-contract mapping (no AutoMapper for a five-field copy).</summary>
    /// <param name="note">Domain entity.</param>
    /// <returns>The response DTO.</returns>
    public static WeatherNoteDto FromEntity(WeatherNote note) =>
        new(note.Id, note.CountryCode, note.CityName, note.Note, DateTime.SpecifyKind(note.CreatedAtUtc, DateTimeKind.Utc));
}
