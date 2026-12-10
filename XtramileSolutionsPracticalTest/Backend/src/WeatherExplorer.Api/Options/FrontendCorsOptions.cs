using Microsoft.Extensions.Options;

namespace WeatherExplorer.Api.Presentation.Options;

/// <summary>
/// <c>Cors</c> configuration section: the explicit list of browser origins allowed to call the API.
/// Override or extend per environment with indexed keys, e.g. <c>Cors__AllowedOrigins__0=https://example.web.app</c>.
/// Note that configuration arrays merge by index: an override at index 0 replaces only the first default entry.
/// CORS only tells browsers which sites may read responses; it is <b>not</b> authentication.
/// </summary>
public sealed class FrontendCorsOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Cors";

    /// <summary>Name of the CORS policy applied to the API.</summary>
    public const string PolicyName = "FrontendCorsPolicy";

    /// <summary>Allowed origins (scheme, host and optional port only).</summary>
    public List<string> AllowedOrigins { get; set; } = [];

    /// <summary>
    /// Normalizes an origin to the exact form browsers send in the <c>Origin</c> header: lowercase
    /// <c>scheme://host[:port]</c>, without trailing slash and with default ports omitted.
    /// </summary>
    /// <param name="value">Configured origin.</param>
    /// <param name="origin">Normalized origin when valid.</param>
    /// <returns><see langword="true"/> for an absolute http/https origin without path, query, fragment, user info or wildcard.</returns>
    public static bool TryNormalizeOrigin(string? value, out string origin)
    {
        origin = string.Empty;
        var trimmed = value?.Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(trimmed)
            || trimmed.Contains('*', StringComparison.Ordinal)
            || !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.AbsolutePath != "/"
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
            || !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        origin = uri.GetLeftPart(UriPartial.Authority).ToLowerInvariant();
        return true;
    }
}

/// <summary>
/// Startup validation for <see cref="FrontendCorsOptions"/>: an empty list, a wildcard or a malformed origin stops the
/// host with a clear message instead of silently producing a policy that blocks (or opens) everything.
/// </summary>
public sealed class FrontendCorsOptionsValidator : IValidateOptions<FrontendCorsOptions>
{
    /// <summary>Validates every configured origin.</summary>
    /// <param name="name">Options instance name (unused; single instance).</param>
    /// <param name="options">Bound options.</param>
    /// <returns>Success, or the list of invalid entries.</returns>
    public ValidateOptionsResult Validate(string? name, FrontendCorsOptions options)
    {
        if (options.AllowedOrigins.Count == 0)
        {
            return ValidateOptionsResult.Fail("Cors:AllowedOrigins must contain at least one origin.");
        }

        var invalid = options.AllowedOrigins.Where(o => !FrontendCorsOptions.TryNormalizeOrigin(o, out _)).ToList();
        return invalid.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"Cors:AllowedOrigins contains invalid entries ({string.Join(", ", invalid.Select(o => $"'{o}'"))}). " +
                "Use explicit http(s)://host[:port] values without paths or wildcards.");
    }
}
