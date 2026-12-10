namespace XtrailePraticalTest.Domain.Entities;

public sealed class WeatherNote {
    public const int MaxNoteLength = 500;

    public Guid Id { get; private set; }

    public Guid CityId { get; private set; }

    public string Note { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    private WeatherNote(Guid cityId, string note, DateTime createdAtUtc) {
        Id = Guid.Empty;
        CityId = cityId;
        Note = note;
        CreatedAtUtc = createdAtUtc;
    }

    public static WeatherNote Create(Guid cityId, string note, DateTime createdAtUtc) {
        if (cityId == Guid.Empty) {
            throw new ArgumentException("City id is required.", nameof(cityId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(note);

        if (createdAtUtc.Kind != DateTimeKind.Utc) {
            throw new ArgumentException("Creation time must be expressed in UTC.", nameof(createdAtUtc));
        }

        return new WeatherNote(cityId, note.Trim(), createdAtUtc);
    }
}
