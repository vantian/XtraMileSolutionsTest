namespace XtrailePraticalTest.Application.Features.WeatherNote.DTOs;

public sealed record WeatherNoteDto(Guid Id, Guid CityId, string Note, DateTime CreatedAtUtc);
