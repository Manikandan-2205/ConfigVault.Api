using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Errors;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Application.Features.Users.Models;
using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;
using FluentResults;
using FluentValidation;

namespace ConfigVault.Application.Features.Users;

public sealed class UserService(
    IUserRepository users,
    IGroupRepository groups,
    IPasswordHasher passwordHasher,
    ICurrentUserService currentUser,
    IAuditService audit,
    IUnitOfWork uow,
    IValidator<CreateUserRequest> createValidator,
    IValidator<UpdateUserRequest> updateValidator,
    IValidator<ResetPasswordRequest> resetPasswordValidator) : IUserService
{
    public async Task<Result<IReadOnlyList<UserDto>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can manage users."));
        }

        var items = await users.GetAllWithGroupsAsync(ct);
        return Result.Ok<IReadOnlyList<UserDto>>(items.Select(MapDto).ToList());
    }

    public async Task<Result<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can create users."));
        }

        var validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var userName = request.UserName.Trim();
        if (await users.UserNameExistsAsync(userName, ct))
        {
            return Result.Fail(AppError.Conflict($"Username '{userName}' already exists."));
        }

        var user = new User
        {
            UserName = userName,
            DisplayName = request.DisplayName.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            PasswordHash = string.IsNullOrWhiteSpace(request.Password) ? null : passwordHasher.Hash(request.Password),
            WindowsSid = string.IsNullOrWhiteSpace(request.WindowsSid) ? null : request.WindowsSid.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        if (request.GroupIds is { Count: > 0 })
        {
            var resolvedGroups = await groups.GetByIdsAsync(request.GroupIds.Distinct(), ct);
            foreach (var group in resolvedGroups)
            {
                user.UserGroups.Add(new UserGroup
                {
                    GroupId = group.GroupId,
                    Group = group,
                    AssignedAt = DateTime.UtcNow
                });
            }
        }

        users.Add(user);
        await uow.SaveChangesAsync(ct);

        await audit.LogAsync(AuditActions.UserCreated, true, target: user.UserName, ct: ct);
        return Result.Ok(MapDto(user));
    }

    public async Task<Result<UserDto>> UpdateAsync(int userId, UpdateUserRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can update users."));
        }

        var validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var user = await users.GetByIdWithGroupsAsync(userId, ct);
        if (user is null)
        {
            return Result.Fail(AppError.NotFound($"User {userId} was not found."));
        }

        if (currentUser.UserId == userId && !request.IsActive)
        {
            return Result.Fail(AppError.Validation("You cannot deactivate your own account."));
        }

        user.DisplayName = request.DisplayName.Trim();
        user.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        user.WindowsSid = string.IsNullOrWhiteSpace(request.WindowsSid) ? null : request.WindowsSid.Trim();
        user.IsActive = request.IsActive;

        if (request.GroupIds is not null)
        {
            var desiredIds = request.GroupIds.Distinct().ToHashSet();
            var toRemove = user.UserGroups.Where(ug => !desiredIds.Contains(ug.GroupId)).ToList();
            users.RemoveUserGroups(toRemove);

            var existingIds = user.UserGroups.Select(ug => ug.GroupId).ToHashSet();
            var toAddIds = desiredIds.Where(id => !existingIds.Contains(id)).ToList();
            if (toAddIds.Count > 0)
            {
                var resolvedGroups = await groups.GetByIdsAsync(toAddIds, ct);
                foreach (var group in resolvedGroups)
                {
                    users.AddUserGroup(new UserGroup
                    {
                        UserId = user.UserId,
                        GroupId = group.GroupId,
                        Group = group,
                        AssignedAt = DateTime.UtcNow
                    });
                }
            }
        }

        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.UserUpdated, true, target: user.UserName, details: $"Active={user.IsActive}", ct: ct);

        var reloaded = await users.GetByIdWithGroupsAsync(userId, ct);
        return Result.Ok(MapDto(reloaded ?? user));
    }

    public async Task<Result> UnlockAsync(int userId, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can unlock users."));
        }

        var user = await users.GetByIdWithGroupsAsync(userId, ct);
        if (user is null)
        {
            return Result.Fail(AppError.NotFound($"User {userId} was not found."));
        }

        user.FailedCount = 0;
        user.LockoutEndAt = null;
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.UserUnlocked, true, target: user.UserName, ct: ct);
        return Result.Ok();
    }

    public async Task<Result> ResetPasswordAsync(int userId, ResetPasswordRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can reset passwords."));
        }

        var validation = await resetPasswordValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var user = await users.GetByIdWithGroupsAsync(userId, ct);
        if (user is null)
        {
            return Result.Fail(AppError.NotFound($"User {userId} was not found."));
        }

        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        user.FailedCount = 0;
        user.LockoutEndAt = null;
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.UserPasswordReset, true, target: user.UserName, ct: ct);
        return Result.Ok();
    }

    public async Task<Result> ResetMfaAsync(int userId, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can reset user MFA."));
        }

        var user = await users.GetByIdWithGroupsAsync(userId, ct);
        if (user is null)
        {
            return Result.Fail(AppError.NotFound($"User {userId} was not found."));
        }

        user.MfaEnabled = false;
        user.MfaSecretEncrypted = null;
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.UserMfaReset, true, target: user.UserName, ct: ct);
        return Result.Ok();
    }

    private static UserDto MapDto(User u) =>
        new(
            u.UserId,
            u.UserName,
            u.DisplayName,
            u.Email,
            u.WindowsSid,
            string.IsNullOrEmpty(u.PasswordHash),
            u.MfaEnabled,
            u.FailedCount,
            u.LockoutEndAt,
            u.IsActive,
            u.CreatedAt,
            u.LastLoginAt,
            u.UserGroups
                .Select(ug => ug.Group)
                .OrderBy(g => g.Name)
                .Select(g => new UserGroupBadgeDto(g.GroupId, g.Name, g.IsSystemAdmin))
                .ToList());
}
