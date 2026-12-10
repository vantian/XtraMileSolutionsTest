namespace WeatherExplorer.Api.Application.Common.Exceptions;

/// <summary>
/// Classifies why an external provider call failed, so Presentation can choose the HTTP status
/// without knowing anything about the provider (PRD §6).
/// </summary>
public enum UpstreamFailureKind
{
    /// <summary>The provider answered with a payload we could not interpret (HTTP 502).</summary>
    InvalidResponse,

    /// <summary>The provider is down, misconfigured or rate-limiting us (HTTP 503).</summary>
    Unavailable,

    /// <summary>The provider did not answer within the configured timeout (HTTP 504).</summary>
    Timeout,
}

/// <summary>
/// Raised by Infrastructure provider adapters for failures of OpenWeatherMap or the country provider.
/// The message must be client-safe: never include API keys, request URLs or raw provider bodies.
/// The original exception is kept as <see cref="Exception.InnerException"/> for server-side logging only.
/// </summary>
public sealed class UpstreamServiceException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="providerName">Logical provider name, e.g. <c>OpenWeatherMap</c>.</param>
    /// <param name="kind">Failure classification used for HTTP status mapping.</param>
    /// <param name="message">Client-safe description.</param>
    /// <param name="innerException">Underlying cause, logged but never returned to clients.</param>
    public UpstreamServiceException(string providerName, UpstreamFailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        ProviderName = providerName;
        Kind = kind;
    }

    /// <summary>Logical provider name.</summary>
    public string ProviderName { get; }

    /// <summary>Failure classification.</summary>
    public UpstreamFailureKind Kind { get; }
}
