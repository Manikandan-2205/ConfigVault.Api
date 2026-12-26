using System.Security.Claims;
using ConfigVault.Api.Middleware;
using ConfigVault.Api.Models;
using ConfigVault.Application.Common.Options;
using ConfigVault.Application.Common.Security;
using ConfigVault.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace ConfigVault.Api.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddConfigVaultAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        // Authentication: RS256 JWT Bearer (default) + Windows Negotiate (for desktop SSO endpoint only)
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer()
        .AddNegotiate();

        // Configure JwtBearer options using the singleton KeyCertificateProvider from DI.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<KeyCertificateProvider>((options, certs) =>
            {
                options.RequireHttpsMetadata = false; // Enforced by UseHttpsRedirection + IIS TLS in prod.
                options.SaveToken = false;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new X509SecurityKey(certs.JwtSigningCertificate),
                    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                    NameClaimType = VaultClaimTypes.Name,
                    RoleClaimType = VaultClaimTypes.Role,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ctx =>
                    {
                        // Block MFA challenge tokens from ever being accepted as API access tokens.
                        var purpose = ctx.Principal?.FindFirstValue(VaultClaimTypes.TokenPurpose);
                        if (!string.Equals(purpose, VaultClaimTypes.PurposeAccess, StringComparison.Ordinal))
                        {
                            ctx.Fail("Invalid token purpose.");
                        }

                        return Task.CompletedTask;
                    },
                    OnChallenge = async ctx =>
                    {
                        ctx.HandleResponse();
                        if (ctx.Response.HasStarted) return;

                        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        ctx.Response.ContentType = "application/json";
                        var traceId = ctx.HttpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
                                      ?? ctx.HttpContext.TraceIdentifier;

                        await ctx.Response.WriteAsJsonAsync(
                            ApiResponse.Fail(
                                "Authentication is required or your token has expired.",
                                StatusCodes.Status401Unauthorized,
                                [new ApiError("UNAUTHORIZED", "Valid Bearer token required.")],
                                traceId));
                    },
                    OnForbidden = async ctx =>
                    {
                        if (ctx.Response.HasStarted) return;

                        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                        ctx.Response.ContentType = "application/json";
                        var traceId = ctx.HttpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
                                      ?? ctx.HttpContext.TraceIdentifier;

                        await ctx.Response.WriteAsJsonAsync(
                            ApiResponse.Fail(
                                "You do not have permission to access this resource.",
                                StatusCodes.Status403Forbidden,
                                [new ApiError("FORBIDDEN", "Insufficient permissions.")],
                                traceId));
                    }
                };
            });

        return services;
    }
}
