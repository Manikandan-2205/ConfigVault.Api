using ConfigVault.Application.Common.Security;
using ConfigVault.Domain.Enums;

namespace ConfigVault.Api.Extensions;

public static class AuthorizationExtensions
{
    public const string AppConfigPolicy = "AppConfigAccess";
    public const string AdminUserPolicy = "AdminUser";
    public const string SystemAdminPolicy = "SystemAdmin";

    public static IServiceCollection AddConfigVaultAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(AppConfigPolicy, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(VaultClaimTypes.ApplicationId)
                      .RequireClaim(VaultClaimTypes.EnvironmentId)
                      .RequireClaim(VaultClaimTypes.ActorType, ActorTypes.Client, ActorTypes.DesktopUser))
            .AddPolicy(AdminUserPolicy, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(VaultClaimTypes.UserId)
                      .RequireClaim(VaultClaimTypes.ActorType, ActorTypes.User))
            .AddPolicy(SystemAdminPolicy, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(VaultClaimTypes.ActorType, ActorTypes.User)
                      .RequireClaim(VaultClaimTypes.IsSystemAdmin, "true"));

        return services;
    }
}
