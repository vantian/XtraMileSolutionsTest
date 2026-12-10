namespace WeatherExplorer.Api.Domain.ValueObjects;

/// <summary>
/// ISO 3166-1 alpha-2 country code (for example <c>ID</c>), normalized to uppercase.
/// Centralizes the "exactly two ASCII letters" rule so the entity, validators and providers agree on one definition.
/// </summary>
public readonly record struct CountryCode
{
    /// <summary>Number of characters in an ISO 3166-1 alpha-2 code.</summary>
    public const int Length = 2;

    private CountryCode(string value) => Value = value;

    /// <summary>The normalized uppercase code.</summary>
    public string Value { get; }

    /// <summary>
    /// Attempts to parse a code after trimming whitespace and upper-casing it.
    /// Only ASCII letters are accepted so lookalike Unicode characters cannot slip into provider queries.
    /// </summary>
    /// <param name="value">Raw user or provider input.</param>
    /// <param name="countryCode">The normalized code when parsing succeeds.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is a valid alpha-2 code.</returns>
    public static bool TryCreate(string? value, out CountryCode countryCode)
    {
        countryCode = default;
        var trimmed = value?.Trim();
        if (trimmed is not { Length: Length } || !trimmed.All(char.IsAsciiLetter))
        {
            return false;
        }

        countryCode = new CountryCode(trimmed.ToUpperInvariant());
        return true;
    }

    /// <summary>Parses a code, throwing when it violates the alpha-2 rule.</summary>
    /// <param name="value">Raw input.</param>
    /// <returns>The normalized code.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is not two ASCII letters.</exception>
    public static CountryCode Create(string? value) =>
        TryCreate(value, out var countryCode)
            ? countryCode
            : throw new ArgumentException("Country code must be exactly two ASCII letters.", nameof(value));

    /// <summary>Returns the normalized code so the value object can be used directly in messages and queries.</summary>
    /// <returns>The uppercase code.</returns>
    public override string ToString() => Value;
}
