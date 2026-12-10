using XtrailePraticalTest.Application.Features.WeatherNote.DTOs;
using WeatherNoteEntity = XtrailePraticalTest.Domain.Entities.WeatherNote;

namespace XtrailePraticalTest.Application.Features.WeatherNote.Mappers;

public static class WeatherNoteMapper {

    public static WeatherNoteDto ToDto(this WeatherNoteEntity weatherNote) =>
        new(weatherNote.Id, weatherNote.CityId, weatherNote.Note, weatherNote.CreatedAtUtc);
}
