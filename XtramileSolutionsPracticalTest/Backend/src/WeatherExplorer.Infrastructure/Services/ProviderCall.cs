using System.Text.Json;
using Polly.CircuitBreaker;
using Polly.Timeout;
using WeatherExplorer.Api.Application.Common.Exceptions;

namespace WeatherExplorer.Api.Infrastructure.Services;

/// <summary>
/// Translates transport, resilience and parsing failures of an outbound provider call into
/// <see cref="UpstreamServiceException"/> with a client-safe message, so every provider fails the same way
/// (502 malformed, 503 unavailable, 504 timeout). Caller cancellation is rethrown untouched to preserve its semantics.
/// </summary>
internal static class ProviderCall
{
    /// <summary>Runs <paramref name="call"/> and classifies any failure.</summary>
    /// <typeparam name="T">Result type.</typeparam>
    /// <param name="providerName">Logical provider name used in messages and logs.</param>
    /// <param name="call">The provider request and response parsing.</param>
    /// <param name="cancellationToken">Caller's cancellation token.</param>
    /// <returns>The call's result.</returns>
    /// <exception cref="UpstreamServiceException">Any provider-side failure.</exception>
    public static async Task<T> ExecuteAsync<T>(string providerName, Func<CancellationToken, Task<T>> call, CancellationToken cancellationToken)
    {
        try
        {
            return await call(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw; // the client went away; not a provider failure
        }
        catch (UpstreamServiceException)
        {
            throw; // already classified by the adapter
        }
        catch (Exception ex) when (ex is TimeoutRejectedException or TaskCanceledException or TimeoutException)
        {
            // TimeoutRejectedException: resilience pipeline timeout; TaskCanceledException: HttpClient.Timeout.
            throw new UpstreamServiceException(providerName, UpstreamFailureKind.Timeout, $"{providerName} did not respond in time.", ex);
        }
        catch (Exception ex) when (ex is HttpRequestException or BrokenCircuitException)
        {
            throw new UpstreamServiceException(providerName, UpstreamFailureKind.Unavailable, $"{providerName} is currently unavailable.", ex);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // NotSupportedException: unexpected content type from ReadFromJsonAsync.
            throw new UpstreamServiceException(providerName, UpstreamFailureKind.InvalidResponse, $"{providerName} returned an invalid response.", ex);
        }
    }

    /// <summary>Builds the exception for a non-success HTTP status that has no more specific meaning.</summary>
    /// <param name="providerName">Logical provider name.</param>
    /// <param name="statusCode">Status returned by the provider.</param>
    /// <returns>An exception classified as unavailable (rate limits, auth/config problems and server errors).</returns>
    public static UpstreamServiceException UnexpectedStatus(string providerName, System.Net.HttpStatusCode statusCode) =>
        new(providerName, UpstreamFailureKind.Unavailable, $"{providerName} is currently unavailable (status {(int)statusCode}).");

    /// <summary>Builds the exception for a payload that parsed but lacks required data.</summary>
    /// <param name="providerName">Logical provider name.</param>
    /// <returns>An exception classified as an invalid response.</returns>
    public static UpstreamServiceException InvalidPayload(string providerName) =>
        new(providerName, UpstreamFailureKind.InvalidResponse, $"{providerName} returned an invalid response.");
}
