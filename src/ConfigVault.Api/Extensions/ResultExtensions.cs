using ConfigVault.Api.Models;
using ConfigVault.Application.Common.Errors;
using FluentResults;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Api.Extensions;

/// <summary>
/// Maps FluentResults Result / Result&lt;T&gt; into our standard ApiResponse envelope and HTTP status code.
/// </summary>
public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(
        this Result<T> result,
        ControllerBase controller,
        string successMessage = "Success",
        int successStatusCode = StatusCodes.Status200OK)
    {
        var traceId = GetTraceId(controller.HttpContext);

        if (result.IsSuccess)
        {
            var body = ApiResponse<T>.Ok(result.Value, successMessage, successStatusCode, traceId);
            return new ObjectResult(body) { StatusCode = successStatusCode };
        }

        var (statusCode, message, errors) = ExtractErrors(result.Errors);
        var failBody = ApiResponse<T>.Fail(message, statusCode, errors, traceId);
        return new ObjectResult(failBody) { StatusCode = statusCode };
    }

    public static IActionResult ToActionResult(
        this Result result,
        ControllerBase controller,
        string successMessage = "Success",
        int successStatusCode = StatusCodes.Status200OK)
    {
        var traceId = GetTraceId(controller.HttpContext);

        if (result.IsSuccess)
        {
            var body = ApiResponse.Ok(successMessage, successStatusCode, traceId);
            return new ObjectResult(body) { StatusCode = successStatusCode };
        }

        var (statusCode, message, errors) = ExtractErrors(result.Errors);
        var failBody = ApiResponse.Fail(message, statusCode, errors, traceId);
        return new ObjectResult(failBody) { StatusCode = statusCode };
    }

    private static (int StatusCode, string Message, IReadOnlyList<ApiError> Errors) ExtractErrors(List<IError> rawErrors)
    {
        var appErrors = rawErrors.OfType<AppError>().ToList();
        if (appErrors.Count > 0)
        {
            var first = appErrors[0];
            var mapped = appErrors.Select(e => new ApiError(e.Code, e.Message, e.Field)).ToList();
            return (first.StatusCode, first.Message, mapped);
        }

        var fallback = rawErrors
            .Select(e => new ApiError("ERROR", e.Message))
            .ToList();
        var message = fallback.FirstOrDefault()?.Message ?? "The request could not be processed.";
        return (StatusCodes.Status400BadRequest, message, fallback);
    }

    private static string GetTraceId(HttpContext httpContext) =>
        httpContext.Response.Headers["X-Correlation-Id"].FirstOrDefault() ?? httpContext.TraceIdentifier;
}
