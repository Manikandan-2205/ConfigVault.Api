namespace ConfigVault.Api.Models;

/// <summary>
/// Standard response envelope returned by every ConfigVault API endpoint.
/// </summary>
public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public int StatusCode { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public IReadOnlyList<ApiError> Errors { get; init; } = [];
    public string? TraceId { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    public static ApiResponse<T> Ok(T data, string message = "Success", int statusCode = 200, string? traceId = null) =>
        new()
        {
            Success = true,
            StatusCode = statusCode,
            Message = message,
            Data = data,
            TraceId = traceId,
            Timestamp = DateTimeOffset.UtcNow
        };

    public static ApiResponse<T> Fail(
        string message,
        int statusCode,
        IReadOnlyList<ApiError>? errors = null,
        string? traceId = null) =>
        new()
        {
            Success = false,
            StatusCode = statusCode,
            Message = message,
            Data = default,
            Errors = errors ?? [],
            TraceId = traceId,
            Timestamp = DateTimeOffset.UtcNow
        };
}

/// <summary>
/// Non-generic response envelope for commands that do not return a payload.
/// </summary>
public sealed class ApiResponse
{
    public bool Success { get; init; }
    public int StatusCode { get; init; }
    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<ApiError> Errors { get; init; } = [];
    public string? TraceId { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    public static ApiResponse Ok(string message = "Success", int statusCode = 200, string? traceId = null) =>
        new()
        {
            Success = true,
            StatusCode = statusCode,
            Message = message,
            TraceId = traceId,
            Timestamp = DateTimeOffset.UtcNow
        };

    public static ApiResponse Fail(
        string message,
        int statusCode,
        IReadOnlyList<ApiError>? errors = null,
        string? traceId = null) =>
        new()
        {
            Success = false,
            StatusCode = statusCode,
            Message = message,
            Errors = errors ?? [],
            TraceId = traceId,
            Timestamp = DateTimeOffset.UtcNow
        };
}
