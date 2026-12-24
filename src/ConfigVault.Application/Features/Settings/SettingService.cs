using System.Security.Cryptography;
using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Errors;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Application.Features.Settings.Models;
using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;
using ConfigVault.Domain.Security;
using FluentResults;
using FluentValidation;

namespace ConfigVault.Application.Features.Settings;

public sealed class SettingService(
    ISettingRepository settings,
    IApplicationRepository applications,
    IEnvironmentRepository environments,
    IUserRepository users,
    IEnvelopeEncryptionService encryption,
    ICurrentUserService currentUser,
    IAuditService audit,
    IUnitOfWork uow,
    IValidator<CreateSettingRequest> createValidator,
    IValidator<UpdateSettingRequest> updateValidator) : ISettingService
{
    private const string MaskedDisplay = "••••••••";

    public async Task<Result<IReadOnlyList<SettingSummaryDto>>> SearchAsync(
        int? applicationId,
        int? environmentId,
        string? search,
        bool includeInactive,
        CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        if (applicationId.HasValue && environmentId.HasValue && !await HasRoleAsync(applicationId.Value, environmentId.Value, AppRole.Viewer, ct))
        {
            return Result.Fail(AppError.Forbidden("You do not have access to this application and environment."));
        }

        var items = await settings.SearchAsync(applicationId, environmentId, search?.Trim(), includeInactive, ct);

        if (!currentUser.IsSystemAdmin)
        {
            var user = await users.GetByIdWithGroupsAsync(currentUser.UserId.Value, ct);
            var allowedPairs = user?.UserGroups
                .Select(ug => ug.Group)
                .Where(g => g.IsActive)
                .SelectMany(g => g.GroupAccesses)
                .Select(ga => (ga.ApplicationId, ga.EnvironmentId))
                .ToHashSet() ?? [];

            items = items.Where(s => allowedPairs.Contains((s.ApplicationId, s.EnvironmentId))).ToList();
        }

        return Result.Ok<IReadOnlyList<SettingSummaryDto>>(items.Select(MapSummary).ToList());
    }

    public async Task<Result<SettingSummaryDto>> CreateAsync(CreateSettingRequest request, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        if (!await HasRoleAsync(request.ApplicationId, request.EnvironmentId, AppRole.Editor, ct))
        {
            return Result.Fail(AppError.Forbidden("Editor role or higher is required to create settings."));
        }

        var app = await applications.GetByIdAsync(request.ApplicationId, ct);
        if (app is null)
        {
            return Result.Fail(AppError.NotFound($"Application {request.ApplicationId} was not found."));
        }

        var env = await environments.GetByIdAsync(request.EnvironmentId, ct);
        if (env is null)
        {
            return Result.Fail(AppError.NotFound($"Environment {request.EnvironmentId} was not found."));
        }

        var keyName = request.KeyName.Trim();
        if (await settings.KeyExistsAsync(request.ApplicationId, request.EnvironmentId, keyName, ct))
        {
            return Result.Fail(AppError.Conflict($"Key '{keyName}' already exists for {app.Code}/{env.Name}."));
        }

        var activeKey = await applications.GetActiveKeyAsync(request.ApplicationId, ct);
        if (activeKey is null)
        {
            return Result.Fail(AppError.Internal("No active encryption key found for this application."));
        }

        var now = DateTime.UtcNow;
        var setting = new Setting
        {
            ApplicationId = app.ApplicationId,
            EnvironmentId = env.EnvironmentId,
            KeyName = keyName,
            Description = request.Description?.Trim(),
            ValueType = request.ValueType.Trim().ToLowerInvariant(),
            IsSecret = request.IsSecret,
            IsClientVisible = request.IsClientVisible,
            CurrentVersion = 1,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            Application = app,
            Environment = env
        };

        var encrypted = EncryptForVersion(activeKey, app.ApplicationId, env.EnvironmentId, keyName, 1, request.Value);
        setting.Values.Add(new SettingValue
        {
            Version = 1,
            CipherValue = encrypted.Cipher,
            Nonce = encrypted.Nonce,
            AuthTag = encrypted.Tag,
            ApplicationKeyId = activeKey.ApplicationKeyId,
            ChangeNote = string.IsNullOrWhiteSpace(request.ChangeNote) ? "Initial value" : request.ChangeNote.Trim(),
            CreatedBy = currentUser.UserId.Value,
            CreatedAt = now
        });

        settings.Add(setting);
        await uow.SaveChangesAsync(ct);

        await audit.LogAsync(AuditActions.SettingCreated, true, app.ApplicationId, env.EnvironmentId,
            $"{app.Code}/{env.Name}/{keyName}", "v1", ct: ct);

        return Result.Ok(MapSummary(setting));
    }

    public async Task<Result<SettingSummaryDto>> UpdateAsync(int settingId, UpdateSettingRequest request, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var setting = await settings.GetByIdWithDetailsAsync(settingId, ct);
        if (setting is null)
        {
            return Result.Fail(AppError.NotFound($"Setting {settingId} was not found."));
        }

        if (!await HasRoleAsync(setting.ApplicationId, setting.EnvironmentId, AppRole.Editor, ct))
        {
            return Result.Fail(AppError.Forbidden("Editor role or higher is required to update settings."));
        }

        setting.Description = request.Description?.Trim();
        setting.ValueType = request.ValueType.Trim().ToLowerInvariant();
        setting.IsSecret = request.IsSecret;
        setting.IsClientVisible = request.IsClientVisible;
        setting.IsActive = request.IsActive;
        setting.UpdatedAt = DateTime.UtcNow;

        var newVersionCreated = false;
        if (request.Value is not null)
        {
            var activeKey = await applications.GetActiveKeyAsync(setting.ApplicationId, ct);
            if (activeKey is null)
            {
                return Result.Fail(AppError.Internal("No active encryption key found for this application."));
            }

            var nextVersion = setting.CurrentVersion + 1;
            var encrypted = EncryptForVersion(
                activeKey, setting.ApplicationId, setting.EnvironmentId, setting.KeyName, nextVersion, request.Value);

            settings.AddValue(new SettingValue
            {
                SettingId = setting.SettingId,
                Version = nextVersion,
                CipherValue = encrypted.Cipher,
                Nonce = encrypted.Nonce,
                AuthTag = encrypted.Tag,
                ApplicationKeyId = activeKey.ApplicationKeyId,
                ChangeNote = string.IsNullOrWhiteSpace(request.ChangeNote) ? $"Updated to v{nextVersion}" : request.ChangeNote.Trim(),
                CreatedBy = currentUser.UserId.Value,
                CreatedAt = DateTime.UtcNow
            });

            setting.CurrentVersion = nextVersion;
            newVersionCreated = true;
        }

        await uow.SaveChangesAsync(ct);

        await audit.LogAsync(AuditActions.SettingUpdated, true, setting.ApplicationId, setting.EnvironmentId,
            $"{setting.Application.Code}/{setting.Environment.Name}/{setting.KeyName}",
            newVersionCreated ? $"v{setting.CurrentVersion}" : "Metadata updated", ct: ct);

        return Result.Ok(MapSummary(setting));
    }

    public async Task<Result<SettingRevealDto>> RevealAsync(int settingId, int? version = null, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var setting = await settings.GetByIdWithDetailsAsync(settingId, ct);
        if (setting is null)
        {
            return Result.Fail(AppError.NotFound($"Setting {settingId} was not found."));
        }

        if (!await HasRoleAsync(setting.ApplicationId, setting.EnvironmentId, AppRole.Editor, ct))
        {
            await audit.LogAsync(AuditActions.SettingRevealed, false, setting.ApplicationId, setting.EnvironmentId,
                $"{setting.Application.Code}/{setting.Environment.Name}/{setting.KeyName}", "Insufficient role", ct: ct);
            return Result.Fail(AppError.Forbidden("Editor role or higher is required to reveal setting values."));
        }

        var targetVersion = version ?? setting.CurrentVersion;
        var row = await settings.GetVersionAsync(setting.SettingId, targetVersion, ct);
        if (row is null)
        {
            return Result.Fail(AppError.NotFound($"Version {targetVersion} was not found for key '{setting.KeyName}'."));
        }

        var plain = DecryptVersion(setting, row);

        await audit.LogAsync(AuditActions.SettingRevealed, true, setting.ApplicationId, setting.EnvironmentId,
            $"{setting.Application.Code}/{setting.Environment.Name}/{setting.KeyName}", $"v{row.Version}", ct: ct);

        return Result.Ok(new SettingRevealDto(setting.SettingId, setting.KeyName, plain, row.Version, setting.IsSecret));
    }

    public async Task<Result<IReadOnlyList<SettingVersionDto>>> GetHistoryAsync(int settingId, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var setting = await settings.GetByIdWithDetailsAsync(settingId, ct);
        if (setting is null)
        {
            return Result.Fail(AppError.NotFound($"Setting {settingId} was not found."));
        }

        if (!await HasRoleAsync(setting.ApplicationId, setting.EnvironmentId, AppRole.Viewer, ct))
        {
            return Result.Fail(AppError.Forbidden("You do not have access to view this setting's history."));
        }

        var history = await settings.GetHistoryAsync(settingId, ct);
        var dtos = history.Select(v => new SettingVersionDto(
            v.SettingValueId,
            v.SettingId,
            v.Version,
            v.ChangeNote,
            v.CreatedBy,
            v.CreatedByUser.UserName,
            v.CreatedAt)).ToList();

        return Result.Ok<IReadOnlyList<SettingVersionDto>>(dtos);
    }

    public async Task<Result<SettingSummaryDto>> RollbackAsync(int settingId, RollbackSettingRequest request, CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var setting = await settings.GetByIdWithDetailsAsync(settingId, ct);
        if (setting is null)
        {
            return Result.Fail(AppError.NotFound($"Setting {settingId} was not found."));
        }

        if (!await HasRoleAsync(setting.ApplicationId, setting.EnvironmentId, AppRole.Editor, ct))
        {
            return Result.Fail(AppError.Forbidden("Editor role or higher is required to roll back settings."));
        }

        var targetRow = await settings.GetVersionAsync(setting.SettingId, request.TargetVersion, ct);
        if (targetRow is null)
        {
            return Result.Fail(AppError.NotFound($"Version {request.TargetVersion} was not found."));
        }

        var activeKey = await applications.GetActiveKeyAsync(setting.ApplicationId, ct);
        if (activeKey is null)
        {
            return Result.Fail(AppError.Internal("No active encryption key found for this application."));
        }

        var plain = DecryptVersion(setting, targetRow);
        var nextVersion = setting.CurrentVersion + 1;
        var encrypted = EncryptForVersion(
            activeKey, setting.ApplicationId, setting.EnvironmentId, setting.KeyName, nextVersion, plain);

        settings.AddValue(new SettingValue
        {
            SettingId = setting.SettingId,
            Version = nextVersion,
            CipherValue = encrypted.Cipher,
            Nonce = encrypted.Nonce,
            AuthTag = encrypted.Tag,
            ApplicationKeyId = activeKey.ApplicationKeyId,
            ChangeNote = string.IsNullOrWhiteSpace(request.ChangeNote)
                ? $"Rollback to v{request.TargetVersion}"
                : request.ChangeNote.Trim(),
            CreatedBy = currentUser.UserId.Value,
            CreatedAt = DateTime.UtcNow
        });

        setting.CurrentVersion = nextVersion;
        setting.UpdatedAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);

        await audit.LogAsync(AuditActions.SettingRolledBack, true, setting.ApplicationId, setting.EnvironmentId,
            $"{setting.Application.Code}/{setting.Environment.Name}/{setting.KeyName}",
            $"v{request.TargetVersion} -> v{nextVersion}", ct: ct);

        return Result.Ok(MapSummary(setting));
    }

    private (byte[] Cipher, byte[] Nonce, byte[] Tag) EncryptForVersion(
        ApplicationKey activeKey,
        int appId,
        int envId,
        string keyName,
        int version,
        string plainText)
    {
        var dataKey = encryption.UnwrapKey(activeKey.WrappedKey, activeKey.CertThumbprint);
        try
        {
            var context = ValueCrypto.BuildContext(appId, envId, keyName, version);
            return ValueCrypto.Encrypt(dataKey, plainText, context);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    private string DecryptVersion(Setting setting, SettingValue value)
    {
        var dataKey = encryption.UnwrapKey(value.ApplicationKey.WrappedKey, value.ApplicationKey.CertThumbprint);
        try
        {
            var context = ValueCrypto.BuildContext(setting.ApplicationId, setting.EnvironmentId, setting.KeyName, value.Version);
            return ValueCrypto.Decrypt(dataKey, value.CipherValue, value.Nonce, value.AuthTag, context);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    private async Task<bool> HasRoleAsync(int applicationId, int environmentId, AppRole minimumRole, CancellationToken ct)
    {
        if (currentUser.IsSystemAdmin)
        {
            return true;
        }

        if (!currentUser.UserId.HasValue)
        {
            return false;
        }

        var role = await users.GetEffectiveRoleAsync(currentUser.UserId.Value, applicationId, environmentId, ct);
        return role >= minimumRole;
    }

    private static SettingSummaryDto MapSummary(Setting s) =>
        new(
            s.SettingId,
            s.ApplicationId,
            s.Application.Code,
            s.EnvironmentId,
            s.Environment.Name,
            s.KeyName,
            s.Description,
            s.ValueType,
            s.IsSecret,
            s.IsClientVisible,
            s.CurrentVersion,
            s.IsActive,
            s.UpdatedAt,
            MaskedDisplay);
}
