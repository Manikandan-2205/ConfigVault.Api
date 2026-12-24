using System.Security.Cryptography;
using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Errors;
using ConfigVault.Application.Features.Applications.Models;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;
using FluentResults;
using FluentValidation;

namespace ConfigVault.Application.Features.Applications;

public sealed class ApplicationService(
    IApplicationRepository applications,
    IEnvironmentRepository environments,
    IUserRepository users,
    IEnvelopeEncryptionService encryption,
    ICurrentUserService currentUser,
    IAuditService audit,
    IUnitOfWork uow,
    IValidator<CreateApplicationRequest> createValidator,
    IValidator<UpdateApplicationRequest> updateValidator) : IApplicationService
{
    public async Task<Result<IReadOnlyList<ApplicationDto>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!currentUser.UserId.HasValue)
        {
            return Result.Fail(AppError.Unauthorized());
        }

        var apps = await applications.GetAllAsync(ct);
        if (!currentUser.IsSystemAdmin)
        {
            var user = await users.GetByIdWithGroupsAsync(currentUser.UserId.Value, ct);
            var allowedAppIds = user?.UserGroups
                .Select(ug => ug.Group)
                .Where(g => g.IsActive)
                .SelectMany(g => g.GroupAccesses)
                .Select(ga => ga.ApplicationId)
                .ToHashSet() ?? [];

            apps = apps.Where(a => allowedAppIds.Contains(a.ApplicationId)).ToList();
        }

        return Result.Ok<IReadOnlyList<ApplicationDto>>(apps.Select(MapDto).ToList());
    }

    public async Task<Result<IReadOnlyList<EnvironmentDto>>> GetEnvironmentsAsync(CancellationToken ct = default)
    {
        var envs = await environments.GetAllAsync(ct);
        return Result.Ok<IReadOnlyList<EnvironmentDto>>(
            envs.Select(e => new EnvironmentDto(e.EnvironmentId, e.Name, e.SortOrder)).ToList());
    }

    public async Task<Result<ApplicationDto>> CreateAsync(CreateApplicationRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can create applications."));
        }

        var validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var code = request.Code.Trim();
        if (await applications.CodeExistsAsync(code, ct))
        {
            return Result.Fail(AppError.Conflict($"Application code '{code}' already exists."));
        }

        var now = DateTime.UtcNow;
        var app = new Domain.Entities.Application
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        var dataKey = encryption.GenerateDataKey();
        try
        {
            var wrapped = encryption.WrapKey(dataKey);
            app.Keys.Add(new ApplicationKey
            {
                KeyVersion = 1,
                WrappedKey = wrapped,
                CertThumbprint = encryption.ActiveKeyWrappingThumbprint,
                IsActive = true,
                CreatedAt = now
            });
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }

        applications.Add(app);
        await uow.SaveChangesAsync(ct);

        await audit.LogAsync(AuditActions.ApplicationCreated, true, app.ApplicationId, target: app.Code, ct: ct);
        return Result.Ok(MapDto(app));
    }

    public async Task<Result<ApplicationDto>> UpdateAsync(int applicationId, UpdateApplicationRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can update applications."));
        }

        var validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var app = await applications.GetByIdAsync(applicationId, ct);
        if (app is null)
        {
            return Result.Fail(AppError.NotFound($"Application {applicationId} was not found."));
        }

        app.Name = request.Name.Trim();
        app.Description = request.Description?.Trim();
        app.IsActive = request.IsActive;
        app.UpdatedAt = DateTime.UtcNow;

        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.ApplicationUpdated, true, app.ApplicationId, target: app.Code,
            details: $"Active={app.IsActive}", ct: ct);

        return Result.Ok(MapDto(app));
    }

    public async Task<Result<ApplicationDto>> RotateKeyAsync(int applicationId, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can rotate encryption keys."));
        }

        var app = await applications.GetByIdAsync(applicationId, ct);
        if (app is null)
        {
            return Result.Fail(AppError.NotFound($"Application {applicationId} was not found."));
        }

        var nextVersion = app.Keys.Count == 0 ? 1 : app.Keys.Max(k => k.KeyVersion) + 1;
        foreach (var existing in app.Keys.Where(k => k.IsActive))
        {
            existing.IsActive = false;
        }

        var dataKey = encryption.GenerateDataKey();
        try
        {
            var newKey = new ApplicationKey
            {
                ApplicationId = app.ApplicationId,
                KeyVersion = nextVersion,
                WrappedKey = encryption.WrapKey(dataKey),
                CertThumbprint = encryption.ActiveKeyWrappingThumbprint,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            applications.AddKey(newKey);
            app.Keys.Add(newKey);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }

        app.UpdatedAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.ApplicationKeyRotated, true, app.ApplicationId, target: app.Code,
            details: $"KeyVersion={nextVersion}", ct: ct);

        return Result.Ok(MapDto(app));
    }

    private static ApplicationDto MapDto(Domain.Entities.Application app)
    {
        var activeKey = app.Keys.FirstOrDefault(k => k.IsActive) ?? app.Keys.OrderByDescending(k => k.KeyVersion).FirstOrDefault();
        return new ApplicationDto(
            app.ApplicationId,
            app.Code,
            app.Name,
            app.Description,
            app.IsActive,
            activeKey?.KeyVersion ?? 0,
            activeKey?.CertThumbprint ?? string.Empty,
            app.CreatedAt,
            app.UpdatedAt);
    }
}
