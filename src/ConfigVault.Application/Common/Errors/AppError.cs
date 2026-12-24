using FluentResults;
using FluentValidation.Results;

namespace ConfigVault.Application.Common.Errors;

/// <summary>
/// Typed FluentResults error carrying a stable error code, HTTP status code, and optional field name.
/// </summary>
public sealed class AppError : Error
{
    public string Code { get; }
    public int StatusCode { get; }
    public string? Field { get; }

    public AppError(string code, string message, int statusCode, string? field = null)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
        Field = field;
        WithMetadata("code", code);
        WithMetadata("statusCode", statusCode);
        if (!string.IsNullOrEmpty(field))
        {
            WithMetadata("field", field);
        }
    }

    public static AppError Validation(string message, string? field = null, string code = "VALIDATION_ERROR") =>
        new(code, message, 400, field);

    public static AppError Unauthorized(string message = "Authentication is required.", string code = "UNAUTHORIZED") =>
        new(code, message, 401);

    public static AppError Forbidden(string message = "You do not have permission to perform this action.", string code = "FORBIDDEN") =>
        new(code, message, 403);

    public static AppError NotFound(string message, string code = "NOT_FOUND") =>
        new(code, message, 404);

    public static AppError Conflict(string message, string code = "CONFLICT") =>
        new(code, message, 409);

    public static AppError Locked(string message, string code = "ACCOUNT_LOCKED") =>
        new(code, message, 423);

    public static AppError Internal(string message = "An unexpected error occurred.", string code = "INTERNAL_ERROR") =>
        new(code, message, 500);

    public static List<IError> FromValidation(ValidationResult validationResult) =>
        validationResult.Errors
            .Select(e => (IError)Validation(e.ErrorMessage, e.PropertyName, "VALIDATION_ERROR"))
            .ToList();
}
