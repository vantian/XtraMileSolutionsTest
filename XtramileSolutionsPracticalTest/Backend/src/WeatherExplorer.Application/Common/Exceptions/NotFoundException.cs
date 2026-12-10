namespace WeatherExplorer.Api.Application.Common.Exceptions;

/// <summary>
/// Raised by handlers when a requested resource (country, weather location or note) does not exist.
/// Presentation maps it to HTTP 404 ProblemDetails; the message is safe to show to clients.
/// </summary>
/// <param name="resourceName">Human-readable resource type, e.g. <c>Country</c>.</param>
/// <param name="key">The identifier that was not found.</param>
public sealed class NotFoundException(string resourceName, object key)
    : Exception($"{resourceName} '{key}' was not found.")
{
    /// <summary>Resource type that was looked up.</summary>
    public string ResourceName { get; } = resourceName;

    /// <summary>Identifier that was looked up.</summary>
    public object Key { get; } = key;
}
