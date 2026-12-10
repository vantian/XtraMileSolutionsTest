using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.Api.Domain.Entities;

/// <summary>
/// A user-authored note about the weather at a specific city. This is the only persisted aggregate.
/// Instances are created exclusively through <see cref="Create"/> so every stored note satisfies the invariants,
/// independent of whether the Application validators ran first.
/// </summary>
public sealed class WeatherNote
{
    /// <summary>Maximum city name length; mirrored by the database CHECK constraint and request validator.</summary>
    public const int MaxCityNameLength = 150;

    /// <summary>Maximum note length; mirrored by the database CHECK constraint and request validator.</summary>
    public const int MaxNoteLength = 1000;

    /// <summary>Required by EF Core materialization only; application code must use <see cref="Create"/>.</summary>
    private WeatherNote()
    {
        CountryCode = string.Empty;
        CityName = string.Empty;
        Note = string.Empty;
    }

    /// <summary>Server-generated identifier (time-ordered GUID v7).</summary>
    public Guid Id { get; private set; }

    /// <summary>Normalized uppercase ISO alpha-2 country code.</summary>
    public string CountryCode { get; private set; }

    /// <summary>Trimmed city name as selected by the user.</summary>
    public string CityName { get; private set; }

    /// <summary>Trimmed note text.</summary>
    public string Note { get; private set; }

    /// <summary>Creation instant in UTC, assigned by the server.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Creates a note after normalizing input (trim, uppercase country) and enforcing invariants.
    /// The identifier is a GUID v7 derived from <paramref name="createdAtUtc"/>, so IDs sort by creation time.
    /// </summary>
    /// <param name="countryCode">ISO alpha-2 country code; case-insensitive.</param>
    /// <param name="cityName">City name; 1–150 characters after trimming.</param>
    /// <param name="note">Note text; 1–1000 characters after trimming.</param>
    /// <param name="createdAtUtc">Server timestamp; must have <see cref="DateTimeKind.Utc"/>.</param>
    /// <returns>A valid, not-yet-persisted note.</returns>
    /// <exception cref="ArgumentException">Thrown when any invariant is violated.</exception>
    public static WeatherNote Create(string countryCode, string cityName, string note, DateTime createdAtUtc)
    {
        var normalizedCountry = ValueObjects.CountryCode.Create(countryCode);
        var normalizedCity = RequireText(cityName, MaxCityNameLength, nameof(cityName));
        var normalizedNote = RequireText(note, MaxNoteLength, nameof(note));

        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Creation time must be expressed in UTC.", nameof(createdAtUtc));
        }

        return new WeatherNote
        {
            Id = Guid.CreateVersion7(new DateTimeOffset(createdAtUtc)),
            CountryCode = normalizedCountry.Value,
            CityName = normalizedCity,
            Note = normalizedNote,
            CreatedAtUtc = createdAtUtc,
        };
    }

    /// <summary>Trims text and enforces the non-empty and maximum-length rules shared by city and note.</summary>
    private static string RequireText(string? value, int maxLength, string parameterName)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Value must not exceed {maxLength} characters.", parameterName);
        }

        return trimmed;
    }
}
