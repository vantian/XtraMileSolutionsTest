using FluentValidation;
using WeatherExplorer.Api.Domain.ValueObjects;

namespace WeatherExplorer.Api.Application.Common.Validation;

/// <summary>
/// Reusable FluentValidation rules so every request applies identical country-code and text rules,
/// matching the Domain invariants (<see cref="CountryCode"/>, <c>WeatherNote</c> limits).
/// </summary>
public static class ValidationRules
{
    /// <summary>Requires an ISO 3166-1 alpha-2 code (two ASCII letters, case-insensitive, surrounding whitespace ignored).</summary>
    /// <typeparam name="T">Request type.</typeparam>
    /// <param name="rule">Rule builder for the country code property.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilderOptions<T, string?> MustBeCountryCode<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => CountryCode.TryCreate(value, out _))
            .WithMessage("'{PropertyName}' must be a two-letter ISO 3166-1 alpha-2 code.");

    /// <summary>Requires non-whitespace text whose trimmed length does not exceed <paramref name="maxLength"/>.</summary>
    /// <typeparam name="T">Request type.</typeparam>
    /// <param name="rule">Rule builder for the text property.</param>
    /// <param name="maxLength">Maximum trimmed length.</param>
    /// <returns>The rule builder for chaining.</returns>
    public static IRuleBuilderOptions<T, string?> MustBeRequiredText<T>(this IRuleBuilder<T, string?> rule, int maxLength) =>
        rule.Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("'{PropertyName}' is required.")
            .Must(value => value is null || value.Trim().Length <= maxLength)
            .WithMessage($"'{{PropertyName}}' must not exceed {maxLength} characters.");
}
