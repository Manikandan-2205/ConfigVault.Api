using System.Diagnostics;

namespace ConfigVault.Api.Middleware;

/// <summary>
/// Structured HTTP request logging (method, path, status, elapsed ms, traceId, actor).
/// Never logs Authorization headers, request bodies, passwords, secrets, or setting values.
/// </summary>
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        await next(context);
        sw.Stop();

        var traceId = context.Items[CorrelationIdMiddleware.HeaderName]?.ToString() ?? context.TraceIdentifier;
        var actor = context.User.Identity?.Name ?? "anonymous";
        var status = context.Response.StatusCode;

        if (status >= 500)
        {
            logger.LogError("HTTP {Method} {Path} -> {StatusCode} in {ElapsedMs}ms [TraceId={TraceId}, Actor={Actor}]",
                context.Request.Method, context.Request.Path.Value, status, sw.ElapsedMilliseconds, traceId, actor);
        }
        else if (status is 401 or 403 or 423 or 429)
        {
            logger.LogWarning("HTTP {Method} {Path} -> {StatusCode} in {ElapsedMs}ms [TraceId={TraceId}, Actor={Actor}]",
                context.Request.Method, context.Request.Path.Value, status, sw.ElapsedMilliseconds, traceId, actor);
        }
        else
        {
            logger.LogInformation("HTTP {Method} {Path} -> {StatusCode} in {ElapsedMs}ms [TraceId={TraceId}, Actor={Actor}]",
                context.Request.Method, context.Request.Path.Value, status, sw.ElapsedMilliseconds, traceId, actor);
        }
    }
}
