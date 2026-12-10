using Microsoft.AspNetCore.Diagnostics;

namespace XtrailePraticalTest.Api.ExceptionHandlers;

public sealed partial class UpstreamExceptionHandler(ILogger<UpstreamExceptionHandler> logger) : IExceptionHandler {

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken) {
        var isTimeout = exception is TaskCanceledException && !httpContext.RequestAborted.IsCancellationRequested;
        if (exception is not HttpRequestException && !isTimeout) {
            return false;
        }

        LogUpstreamFailure(logger, exception, httpContext.Request.Path);

        var result = isTimeout
            ? TypedResults.Problem(detail: "The external service did not respond in time.", statusCode: StatusCodes.Status504GatewayTimeout)
            : TypedResults.Problem(detail: "The external service is unavailable. Try again later.", statusCode: StatusCodes.Status503ServiceUnavailable);

        await result.ExecuteAsync(httpContext);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "External service call failed for {Path}")]
    private static partial void LogUpstreamFailure(ILogger logger, Exception exception, PathString path);
}
