using System.Security.Claims;
using System.Threading.RateLimiting;
using ConfigVault.Api.Middleware;
using ConfigVault.Api.Models;
using ConfigVault.Application.Common.Security;
using Microsoft.AspNetCore.RateLimiting;

namespace ConfigVault.Api.Extensions;

public static class RateLimitingExtensions
{
    public const string AuthRateLimitPolicy = "auth-policy";
    public const string ApiRateLimitPolicy = "api-policy";

    public static IServiceCollection AddConfigVaultRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (ctx, ct) =>
            {
                ctx.HttpContext.Response.ContentType = "application/json";
                var traceId = ctx.HttpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
                              ?? ctx.HttpContext.TraceIdentifier;

                await ctx.HttpContext.Response.WriteAsJsonAsync(
                    ApiResponse.Fail(
                        "Too many requests. Please slow down and try again shortly.",
                        StatusCodes.Status429TooManyRequests,
                        [new ApiError("RATE_LIMITED", "Rate limit exceeded.")],
                        traceId),
                    ct);
            };

            options.AddPolicy(AuthRateLimitPolicy, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 4,
                        QueueLimit = 0
                    }));

            options.AddPolicy(ApiRateLimitPolicy, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(
                    httpContext.User.FindFirstValue(VaultClaimTypes.ClientId)
                    ?? httpContext.User.FindFirstValue(VaultClaimTypes.UserId)
                    ?? httpContext.Connection.RemoteIpAddress?.ToString()
                    ?? "unknown",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 180,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 4,
                        QueueLimit = 0
                    }));
        });

        return services;
    }
}
