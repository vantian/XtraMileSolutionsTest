using System.ComponentModel.DataAnnotations;

namespace WeatherExplorer.Api.Infrastructure.Options;

/// <summary>
/// <c>Database</c> configuration section. The default is a named, shared-cache in-memory SQLite database:
/// every connection using this string sees the same data while at least one connection stays open.
/// </summary>
public sealed class DatabaseOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Database";

    /// <summary>SQLite connection string, e.g. <c>Data Source=WeatherExplorer;Mode=Memory;Cache=Shared</c>.</summary>
    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}

/// <summary>
/// <c>OpenWeatherMap</c> configuration section. The API key is supplied at runtime
/// (e.g. environment variable <c>OpenWeatherMap__ApiKey</c>) and never reaches the frontend.
/// </summary>
public sealed class OpenWeatherMapOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "OpenWeatherMap";

    /// <summary>Placeholder committed in appsettings; treated as "not configured" so no request is sent with it.</summary>
    public const string PlaceholderApiKey = "YOUR_API_KEY";

    /// <summary>Provider base address, e.g. <c>https://api.openweathermap.org/</c>.</summary>
    [Required]
    public Uri? BaseUrl { get; set; }

    /// <summary>Provider API key (secret; redacted from logs and errors).</summary>
    [Required]
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Per-attempt timeout in seconds; the total request budget is twice this to allow one retry.</summary>
    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 15;
}

/// <summary><c>Countries</c> configuration section for the CountriesNow location provider.</summary>
public sealed class CountriesOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Countries";

    /// <summary>Provider base address, e.g. <c>https://countriesnow.space/</c>.</summary>
    [Required]
    public Uri? BaseUrl { get; set; }

    /// <summary>Per-attempt timeout in seconds; the total request budget is twice this to allow one retry.</summary>
    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 15;

    /// <summary>How long a successful country/city snapshot is cached. Failures are never cached.</summary>
    [Range(1, 1440)]
    public int CacheDurationMinutes { get; set; } = 60;
}
