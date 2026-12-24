using ConfigVault.Application.Features.ApiClients;
using ConfigVault.Application.Features.ApiClients.Models;
using ConfigVault.Application.Features.ApiClients.Validators;
using ConfigVault.Application.Features.Applications;
using ConfigVault.Application.Features.Applications.Models;
using ConfigVault.Application.Features.Applications.Validators;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Application.Features.Auth;
using ConfigVault.Application.Features.Auth.Models;
using ConfigVault.Application.Features.Auth.Validators;
using ConfigVault.Application.Features.Configuration;
using ConfigVault.Application.Features.Groups;
using ConfigVault.Application.Features.Groups.Models;
using ConfigVault.Application.Features.Groups.Validators;
using ConfigVault.Application.Features.Settings;
using ConfigVault.Application.Features.Settings.Models;
using ConfigVault.Application.Features.Settings.Validators;
using ConfigVault.Application.Features.Users;
using ConfigVault.Application.Features.Users.Models;
using ConfigVault.Application.Features.Users.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ConfigVault.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddConfigVaultApplication(this IServiceCollection services)
    {
        // Application services (use cases)
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IConfigReadService, ConfigReadService>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<ISettingService, SettingService>();
        services.AddScoped<IApiClientService, ApiClientService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IGroupService, GroupService>();

        // Request validators
        services.AddScoped<IValidator<AppTokenRequest>, AppTokenRequestValidator>();
        services.AddScoped<IValidator<WindowsAuthRequest>, WindowsAuthRequestValidator>();
        services.AddScoped<IValidator<AdminLoginRequest>, AdminLoginRequestValidator>();
        services.AddScoped<IValidator<MfaVerifyRequest>, MfaVerifyRequestValidator>();
        services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
        services.AddScoped<IValidator<CreateApplicationRequest>, CreateApplicationRequestValidator>();
        services.AddScoped<IValidator<UpdateApplicationRequest>, UpdateApplicationRequestValidator>();
        services.AddScoped<IValidator<CreateSettingRequest>, CreateSettingRequestValidator>();
        services.AddScoped<IValidator<UpdateSettingRequest>, UpdateSettingRequestValidator>();
        services.AddScoped<IValidator<CreateApiClientRequest>, CreateApiClientRequestValidator>();
        services.AddScoped<IValidator<UpdateApiClientRequest>, UpdateApiClientRequestValidator>();
        services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();
        services.AddScoped<IValidator<UpdateUserRequest>, UpdateUserRequestValidator>();
        services.AddScoped<IValidator<ResetPasswordRequest>, ResetPasswordRequestValidator>();
        services.AddScoped<IValidator<CreateGroupRequest>, CreateGroupRequestValidator>();
        services.AddScoped<IValidator<UpdateGroupRequest>, UpdateGroupRequestValidator>();
        services.AddScoped<IValidator<SetGroupAccessRequest>, SetGroupAccessRequestValidator>();

        return services;
    }
}
