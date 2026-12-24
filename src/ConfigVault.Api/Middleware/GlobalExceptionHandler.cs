using ConfigVault.Api.Models;
using Microsoft.AspNetCore.Diagnostics;

namespace ConfigVault.Api.Middleware;

/// <summary>
/// Global exception handler returning a sanitized ApiResponse JSON payload without leaking secrets or stack traces.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = httpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
                      ?? httpContext.TraceIdentifier;

        logger.LogError(exception, "Unhandled exception on {Method} {Path} [TraceId={TraceId}]",
            httpContext.Request.Method, httpContext.Request.Path.Value, traceId);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/json";

        var body = ApiResponse.Fail(
            "An unexpected server error occurred. Please contact support with the traceId.",
            StatusCodes.Status500InternalServerError,
            [new ApiError("INTERNAL_ERROR", "Unexpected error.")],
            traceId);

        await httpContext.Response.WriteAsJsonAsync(body, cancellationToken);
        return true;
    }
}
