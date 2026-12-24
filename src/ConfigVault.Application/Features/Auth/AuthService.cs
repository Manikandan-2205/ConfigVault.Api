using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Errors;
using ConfigVault.Application.Common.Options;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Application.Features.Auth.Models;
using ConfigVault.Application.Features.Users.Models;
using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;
using ConfigVault.Domain.Security;
using FluentResults;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ConfigVault.Application.Features.Auth;

public sealed class AuthService(
    IApiClientRepository apiClients,
    IUserRepository users,
    IApplicationRepository applications,
    IEnvironmentRepository environments,
    IPasswordHasher passwordHasher,
    ISecretHasher secretHasher,
    ITotpService totp,
    IEnvelopeEncryptionService encryption,
    IJwtTokenService jwt,
    ICurrentUserService currentUser,
    IAuditService audit,
    IUnitOfWork uow,
    IOptions<SecurityOptions> security,
    IValidator<AppTokenRequest> appTokenValidator,
    IValidator<WindowsAuthRequest> windowsValidator,
    IValidator<AdminLoginRequest> adminLoginValidator,
    IValidator<MfaVerifyRequest> mfaVerifyValidator,
    IValidator<ChangePasswordRequest> changePasswordValidator) : IAuthService
{
    private readonly SecurityOptions _security = security.Value;

    public async Task<Result<TokenResponse>> IssueAppTokenAsync(
        AppTokenRequest request,
        string? verifiedClientCertThumbprint,
        CancellationToken ct = default)
    {
        var effectiveRequest = request with
        {
            ClientCertThumbprint = verifiedClientCertThumbprint
        };

        var validation = await appTokenValidator.ValidateAsync(effectiveRequest, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        if (_security.RequireClientCertificateForAppToken && string.IsNullOrWhiteSpace(verifiedClientCertThumbprint))
        {
            await audit.LogAsync(AuditActions.AppTokenDenied, false, target: request.ClientId,
                details: "Client certificate required", actorTypeOverride: ActorTypes.Client, actorNameOverride: request.ClientId, ct: ct);
            return Result.Fail(AppError.Unauthorized("A valid client certificate is required."));
        }

        var client = await apiClients.GetByClientIdAsync(request.ClientId.Trim(), ct);
        if (client is null || !client.IsActive || !client.Application.IsActive)
        {
            await audit.LogAsync(AuditActions.AppTokenDenied, false, target: request.ClientId,
                details: "Unknown or inactive client", actorTypeOverride: ActorTypes.Client, actorNameOverride: request.ClientId, ct: ct);
            return Result.Fail(AppError.Unauthorized("Invalid client credentials."));
        }

        if (client.ExpiresAt.HasValue && client.ExpiresAt.Value <= DateTime.UtcNow)
        {
            await audit.LogAsync(AuditActions.AppTokenDenied, false, client.ApplicationId, client.EnvironmentId,
                client.ClientId, "Client expired", ActorTypes.Client, client.ClientId, ct);
            return Result.Fail(AppError.Unauthorized("Client credentials have expired."));
        }

        if (!IpAllowListMatcher.IsAllowed(client.AllowedIps, currentUser.IpAddress))
        {
            await audit.LogAsync(AuditActions.AppTokenDenied, false, client.ApplicationId, client.EnvironmentId,
                client.ClientId, "IP address not allowed", ActorTypes.Client, client.ClientId, ct);
            return Result.Fail(AppError.Forbidden("Client IP address is not permitted.", "IP_NOT_ALLOWED"));
        }

        var certMatched = false;
        if (!string.IsNullOrWhiteSpace(verifiedClientCertThumbprint) && !string.IsNullOrWhiteSpace(client.CertThumbprint))
        {
            var expected = NormalizeThumbprint(client.CertThumbprint);
            var actual = NormalizeThumbprint(verifiedClientCertThumbprint);
            certMatched = string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);
        }

        var secretMatched = false;
        if (!string.IsNullOrWhiteSpace(request.ClientSecret)
            && client.SecretHash is { Length: > 0 }
            && client.SecretSalt is { Length: > 0 })
        {
            secretMatched = secretHasher.Verify(request.ClientSecret, client.SecretHash, client.SecretSalt);
        }

        if (!certMatched && !secretMatched)
        {
            await audit.LogAsync(AuditActions.AppTokenDenied, false, client.ApplicationId, client.EnvironmentId,
                client.ClientId, "Credential mismatch", ActorTypes.Client, client.ClientId, ct);
            return Result.Fail(AppError.Unauthorized("Invalid client credentials."));
        }

        client.LastUsedAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);

        var issued = jwt.IssueAppToken(
            client.ApiClientId,
            client.ClientId,
            client.ApplicationId,
            client.Application.Code,
            client.EnvironmentId,
            client.Environment.Name);

        await audit.LogAsync(AuditActions.AppTokenIssued, true, client.ApplicationId, client.EnvironmentId,
            client.ClientId, certMatched ? "Certificate auth" : "Secret auth", ActorTypes.Client, client.ClientId, ct);

        return Result.Ok(new TokenResponse(
            issued.AccessToken,
            "Bearer",
            issued.ExpiresAt,
            ActorTypes.Client,
            client.ClientId,
            client.Application.Code,
            client.Environment.Name));
    }

    public async Task<Result<TokenResponse>> IssueWindowsTokenAsync(
        WindowsAuthRequest request,
        string? verifiedWindowsSid,
        string? verifiedWindowsName,
        CancellationToken ct = default)
    {
        var validation = await windowsValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        if (string.IsNullOrWhiteSpace(verifiedWindowsSid))
        {
            return Result.Fail(AppError.Unauthorized("Windows authentication is required."));
        }

        var actorName = verifiedWindowsName ?? verifiedWindowsSid;
        var user = await users.GetByWindowsSidWithGroupsAsync(verifiedWindowsSid, ct);
        if (user is null || !user.IsActive)
        {
            await audit.LogAsync(AuditActions.WindowsLoginDenied, false, target: request.ApplicationCode,
                details: "Unregistered or inactive Windows user", actorTypeOverride: ActorTypes.DesktopUser, actorNameOverride: actorName, ct: ct);
            return Result.Fail(AppError.Forbidden("Windows account is not authorized for ConfigVault."));
        }

        var app = await applications.GetByCodeAsync(request.ApplicationCode.Trim(), ct);
        var env = await environments.GetByNameAsync(request.EnvironmentName.Trim(), ct);
        if (app is null || !app.IsActive || env is null)
        {
            await audit.LogAsync(AuditActions.WindowsLoginDenied, false, app?.ApplicationId, env?.EnvironmentId,
                $"{request.ApplicationCode}/{request.EnvironmentName}", "Application or environment not found",
                ActorTypes.DesktopUser, user.UserName, ct);
            return Result.Fail(AppError.Forbidden("Access denied for the requested application and environment."));
        }

        var isSysAdmin = await users.IsSystemAdminAsync(user.UserId, ct);
        var role = await users.GetEffectiveRoleAsync(user.UserId, app.ApplicationId, env.EnvironmentId, ct);
        if (!isSysAdmin && role == AppRole.None)
        {
            await audit.LogAsync(AuditActions.WindowsLoginDenied, false, app.ApplicationId, env.EnvironmentId,
                $"{app.Code}/{env.Name}", "Missing group access", ActorTypes.DesktopUser, user.UserName, ct);
            return Result.Fail(AppError.Forbidden("Your group does not have access to this application and environment."));
        }

        user.LastLoginAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);

        var issued = jwt.IssueDesktopUserToken(
            user.UserId,
            user.UserName,
            app.ApplicationId,
            app.Code,
            env.EnvironmentId,
            env.Name);

        await audit.LogAsync(AuditActions.WindowsLoginSucceeded, true, app.ApplicationId, env.EnvironmentId,
            $"{app.Code}/{env.Name}", "Desktop client-visible token issued", ActorTypes.DesktopUser, user.UserName, ct);

        return Result.Ok(new TokenResponse(
            issued.AccessToken,
            "Bearer",
            issued.ExpiresAt,
            ActorTypes.DesktopUser,
            user.UserName,
            app.Code,
            env.Name,
            isSysAdmin,
            user.MfaEnabled));
    }

    public async Task<Result<AdminLoginResponse>> AdminLoginAsync(AdminLoginRequest request, CancellationToken ct = default)
    {
        var validation = await adminLoginValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var userName = request.UserName.Trim();
        var user = await users.GetByUserNameWithGroupsAsync(userName, ct);
        if (user is null || !user.IsActive || string.IsNullOrEmpty(user.PasswordHash))
        {
            await audit.LogAsync(AuditActions.AdminLoginFailed, false, target: userName,
                details: "Invalid credentials", actorTypeOverride: ActorTypes.User, actorNameOverride: userName, ct: ct);
            return Result.Fail(AppError.Unauthorized("Invalid username or password."));
        }

        if (user.LockoutEndAt.HasValue && user.LockoutEndAt.Value > DateTime.UtcNow)
        {
            await audit.LogAsync(AuditActions.AdminLoginFailed, false, target: user.UserName,
                details: "Account locked out", actorTypeOverride: ActorTypes.User, actorNameOverride: user.UserName, ct: ct);
            return Result.Fail(AppError.Locked($"Account is locked until {user.LockoutEndAt.Value:u}."));
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return await HandleFailedAttemptAsync(user, AuditActions.AdminLoginFailed, "Invalid password", ct);
        }

        user.FailedCount = 0;
        user.LockoutEndAt = null;
        await uow.SaveChangesAsync(ct);

        if (user.MfaEnabled && user.MfaSecretEncrypted is { Length: > 0 })
        {
            var challenge = jwt.IssueMfaChallengeToken(user.UserId, user.UserName);
            await audit.LogAsync(AuditActions.AdminMfaChallengeIssued, true, target: user.UserName,
                actorTypeOverride: ActorTypes.User, actorNameOverride: user.UserName, ct: ct);
            return Result.Ok(new AdminLoginResponse(true, challenge.AccessToken, null));
        }

        var token = await IssueAdminTokenAndAuditAsync(user, AuditActions.AdminLoginSucceeded, ct);
        return Result.Ok(new AdminLoginResponse(false, null, token));
    }

    public async Task<Result<TokenResponse>> VerifyMfaAsync(MfaVerifyRequest request, CancellationToken ct = default)
    {
        var validation = await mfaVerifyValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var claims = jwt.ValidateMfaChallengeToken(request.ChallengeToken);
        if (claims is null)
        {
            return Result.Fail(AppError.Unauthorized("MFA challenge token is invalid or expired.", "MFA_CHALLENGE_INVALID"));
        }

        var user = await users.GetByIdWithGroupsAsync(claims.UserId, ct);
        if (user is null || !user.IsActive || user.MfaSecretEncrypted is not { Length: > 0 })
        {
            return Result.Fail(AppError.Unauthorized("Invalid MFA session."));
        }

        if (user.LockoutEndAt.HasValue && user.LockoutEndAt.Value > DateTime.UtcNow)
        {
            return Result.Fail(AppError.Locked($"Account is locked until {user.LockoutEndAt.Value:u}."));
        }

        var secretBase32 = encryption.DecryptMfaSecret(user.MfaSecretEncrypted);
        if (!totp.VerifyCode(secretBase32, request.Code))
        {
            await HandleFailedAttemptAsync(user, AuditActions.AdminMfaFailed, "Invalid MFA code", ct);
            return Result.Fail(AppError.Unauthorized("Invalid verification code.", "MFA_INVALID_CODE"));
        }

        user.FailedCount = 0;
        user.LockoutEndAt = null;
        var token = await IssueAdminTokenAndAuditAsync(user, AuditActions.AdminMfaVerified, ct);
        return Result.Ok(token);
    }

    public async Task<Result<MfaSetupResponse>> SetupMfaAsync(CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var user = await users.GetByIdWithGroupsAsync(currentUser.UserId.Value, ct);
        if (user is null || !user.IsActive)
        {
            return Result.Fail(AppError.NotFound("User not found."));
        }

        var secret = totp.GenerateSecretBase32();
        user.MfaSecretEncrypted = encryption.EncryptMfaSecret(secret);
        user.MfaEnabled = false;
        await uow.SaveChangesAsync(ct);

        var uri = totp.BuildOtpAuthUri(_security.MfaIssuerName, user.UserName, secret);
        return Result.Ok(new MfaSetupResponse(secret, uri));
    }

    public async Task<Result> ConfirmMfaAsync(MfaConfirmRequest request, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var user = await users.GetByIdWithGroupsAsync(currentUser.UserId.Value, ct);
        if (user is null || user.MfaSecretEncrypted is not { Length: > 0 })
        {
            return Result.Fail(AppError.Validation("Start MFA setup first before confirming."));
        }

        var secret = encryption.DecryptMfaSecret(user.MfaSecretEncrypted);
        if (!totp.VerifyCode(secret, request.Code))
        {
            await audit.LogAsync(AuditActions.AdminMfaFailed, false, target: user.UserName, details: "MFA enrollment verification failed", ct: ct);
            return Result.Fail(AppError.Validation("The 6-digit verification code is invalid.", "code"));
        }

        user.MfaEnabled = true;
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.AdminMfaEnabled, true, target: user.UserName, ct: ct);
        return Result.Ok();
    }

    public async Task<Result> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var validation = await changePasswordValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var user = await users.GetByIdWithGroupsAsync(currentUser.UserId.Value, ct);
        if (user is null || string.IsNullOrEmpty(user.PasswordHash))
        {
            return Result.Fail(AppError.Validation("Password changes apply only to local accounts."));
        }

        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            await audit.LogAsync(AuditActions.PasswordChanged, false, target: user.UserName, details: "Current password mismatch", ct: ct);
            return Result.Fail(AppError.Unauthorized("Current password is incorrect."));
        }

        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.PasswordChanged, true, target: user.UserName, ct: ct);
        return Result.Ok();
    }

    public async Task<Result<CurrentProfileDto>> GetProfileAsync(CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var user = await users.GetByIdWithGroupsAsync(currentUser.UserId.Value, ct);
        if (user is null)
        {
            return Result.Fail(AppError.NotFound("User not found."));
        }

        var activeGroups = user.UserGroups.Select(ug => ug.Group).Where(g => g.IsActive).ToList();
        return Result.Ok(new CurrentProfileDto(
            user.UserId,
            user.UserName,
            user.DisplayName,
            user.Email,
            string.IsNullOrEmpty(user.PasswordHash),
            user.MfaEnabled,
            activeGroups.Any(g => g.IsSystemAdmin),
            activeGroups.Select(g => g.Name).OrderBy(n => n).ToList()));
    }

    private async Task<TokenResponse> IssueAdminTokenAndAuditAsync(User user, string auditAction, CancellationToken ct)
    {
        var isSysAdmin = user.UserGroups.Any(ug => ug.Group.IsActive && ug.Group.IsSystemAdmin);
        user.LastLoginAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);

        var issued = jwt.IssueAdminUserToken(user.UserId, user.UserName, isSysAdmin, user.MfaEnabled);
        await audit.LogAsync(auditAction, true, target: user.UserName,
            actorTypeOverride: ActorTypes.User, actorNameOverride: user.UserName, ct: ct);

        return new TokenResponse(
            issued.AccessToken,
            "Bearer",
            issued.ExpiresAt,
            ActorTypes.User,
            user.UserName,
            IsSystemAdmin: isSysAdmin,
            MfaEnabled: user.MfaEnabled);
    }

    private async Task<Result<AdminLoginResponse>> HandleFailedAttemptAsync(
        User user,
        string action,
        string detail,
        CancellationToken ct)
    {
        user.FailedCount += 1;
        if (user.FailedCount >= _security.MaxFailedLoginAttempts)
        {
            user.LockoutEndAt = DateTime.UtcNow.AddMinutes(_security.LockoutMinutes);
            user.FailedCount = 0;
            await uow.SaveChangesAsync(ct);
            await audit.LogAsync(AuditActions.AdminAccountLocked, false, target: user.UserName,
                details: $"Locked for {_security.LockoutMinutes} min", actorTypeOverride: ActorTypes.User, actorNameOverride: user.UserName, ct: ct);
            return Result.Fail(AppError.Locked($"Account locked for {_security.LockoutMinutes} minutes after repeated failures."));
        }

        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(action, false, target: user.UserName, details: detail,
            actorTypeOverride: ActorTypes.User, actorNameOverride: user.UserName, ct: ct);
        return Result.Fail(AppError.Unauthorized("Invalid username or password."));
    }

    private static string NormalizeThumbprint(string value) =>
        value.Replace(" ", string.Empty, StringComparison.Ordinal)
             .Replace(":", string.Empty, StringComparison.Ordinal)
             .Trim();
}
