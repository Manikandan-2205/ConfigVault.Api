using ConfigVault.Api.Middleware;
using ConfigVault.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace ConfigVault.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public const string AuthRateLimitPolicy = RateLimitingExtensions.AuthRateLimitPolicy;
    public const string ApiRateLimitPolicy = RateLimitingExtensions.ApiRateLimitPolicy;
    public const string AppConfigPolicy = AuthorizationExtensions.AppConfigPolicy;
    public const string AdminUserPolicy = AuthorizationExtensions.AdminUserPolicy;
    public const string SystemAdminPolicy = AuthorizationExtensions.SystemAdminPolicy;

    public static IServiceCollection AddConfigVaultApiSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddConfigVaultAuthentication(configuration)
            .AddConfigVaultAuthorization()
            .AddConfigVaultRateLimiting()
            .AddConfigVaultSwagger()
            .AddConfigVaultCors(configuration);

        // Uniform ApiResponse envelope for ASP.NET model-binding failures
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(kv => kv.Value is { Errors.Count: > 0 })
                    .SelectMany(kv => kv.Value!.Errors.Select(e =>
                        new ApiError("VALIDATION_ERROR", string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage, kv.Key)))
                    .ToList();

                var traceId = context.HttpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
                              ?? context.HttpContext.TraceIdentifier;

                var body = ApiResponse.Fail(
                    errors.FirstOrDefault()?.Message ?? "Request validation failed.",
                    StatusCodes.Status400BadRequest,
                    errors,
                    traceId);

                return new BadRequestObjectResult(body);
            };
        });

        return services;
    }
}
