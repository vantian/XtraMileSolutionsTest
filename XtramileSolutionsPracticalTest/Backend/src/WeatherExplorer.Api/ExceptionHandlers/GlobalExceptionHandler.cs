using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WeatherExplorer.Api.Application.Common.Exceptions;

namespace WeatherExplorer.Api.Presentation.ExceptionHandlers;

/// <summary>
/// Single place that turns exceptions into RFC 9457 ProblemDetails responses (PRD §6):
/// <list type="table">
/// <item><term>400</term><description><see cref="ValidationException"/> (errors keyed by camelCase property) and malformed requests.</description></item>
/// <item><term>404</term><description><see cref="NotFoundException"/>.</description></item>
/// <item><term>502/503/504</term><description><see cref="UpstreamServiceException"/> by <see cref="UpstreamFailureKind"/>.</description></item>
/// <item><term>500</term><description>Anything else, with a generic message.</description></item>
/// </list>
/// Responses never contain stack traces, exception types, provider URLs or secrets; details go to the server log only.
/// The trace ID added by <c>CustomizeProblemDetails</c> lets a client report correlate with the log entry.
/// </summary>
/// <param name="problemDetailsService">Writes ProblemDetails honouring content negotiation and customization.</param>
/// <param name="logger">Structured logger.</param>
public sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    /// <summary>Maps the exception and writes the response.</summary>
    /// <param name="httpContext">Current request.</param>
    /// <param name="exception">Unhandled exception.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns><see langword="true"/> when the exception was handled.</returns>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected: nobody is listening, so write nothing (499 is the conventional log status).
            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        var problem = exception switch
        {
            ValidationException validation => CreateValidationProblem(validation),
            NotFoundException notFound => Problem(StatusCodes.Status404NotFound, "Resource not found", notFound.Message),
            UpstreamServiceException upstream => CreateUpstreamProblem(upstream),
            BadHttpRequestException badRequest => Problem(badRequest.StatusCode, "Invalid request", "The request could not be read. Check the URL, headers and JSON body."),
            _ => null,
        };

        if (problem is null)
        {
            LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
            problem = Problem(StatusCodes.Status500InternalServerError, "Unexpected error", "An unexpected error occurred. Use the traceId when reporting this problem.");
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    /// <summary>Groups FluentValidation failures by camelCase property so keys match the JSON field names.</summary>
    private static ValidationProblemDetails CreateValidationProblem(ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        return new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
        };
    }

    /// <summary>Maps provider failures and logs the inner cause (never returned to the client).</summary>
    private ProblemDetails CreateUpstreamProblem(UpstreamServiceException exception)
    {
        LogUpstreamFailure(logger, exception, exception.ProviderName, exception.Kind);
        return exception.Kind switch
        {
            UpstreamFailureKind.Timeout => Problem(StatusCodes.Status504GatewayTimeout, "Upstream timeout", exception.Message),
            UpstreamFailureKind.InvalidResponse => Problem(StatusCodes.Status502BadGateway, "Invalid upstream response", exception.Message),
            _ => Problem(StatusCodes.Status503ServiceUnavailable, "Upstream service unavailable", exception.Message),
        };
    }

    private static ProblemDetails Problem(int status, string title, string detail) => new() { Status = status, Title = title, Detail = detail };

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, PathString path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Provider} failure ({Kind})")]
    private static partial void LogUpstreamFailure(ILogger logger, Exception exception, string provider, UpstreamFailureKind kind);
}
