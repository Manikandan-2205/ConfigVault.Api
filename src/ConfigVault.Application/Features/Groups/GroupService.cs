using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Errors;
using ConfigVault.Application.Features.Audit;
using ConfigVault.Application.Features.Groups.Models;
using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;
using FluentResults;
using FluentValidation;

namespace ConfigVault.Application.Features.Groups;

public sealed class GroupService(
    IGroupRepository groups,
    IUserRepository users,
    IApplicationRepository applications,
    IEnvironmentRepository environments,
    ICurrentUserService currentUser,
    IAuditService audit,
    IUnitOfWork uow,
    IValidator<CreateGroupRequest> createValidator,
    IValidator<UpdateGroupRequest> updateValidator,
    IValidator<SetGroupAccessRequest> accessValidator) : IGroupService
{
    public async Task<Result<IReadOnlyList<GroupDto>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can manage groups."));
        }

        var items = await groups.GetSummariesAsync(ct);
        return Result.Ok<IReadOnlyList<GroupDto>>(items);
    }

    public async Task<Result<GroupDetailDto>> GetByIdAsync(int groupId, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can view group details."));
        }

        var group = await groups.GetByIdWithDetailsAsync(groupId, ct);
        if (group is null)
        {
            return Result.Fail(AppError.NotFound($"Group {groupId} was not found."));
        }

        return Result.Ok(MapDetail(group));
    }

    public async Task<Result<GroupDto>> CreateAsync(CreateGroupRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can create groups."));
        }

        var validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var name = request.Name.Trim();
        if (await groups.NameExistsAsync(name, ct: ct))
        {
            return Result.Fail(AppError.Conflict($"Group '{name}' already exists."));
        }

        var group = new Group
        {
            Name = name,
            Description = request.Description?.Trim(),
            IsSystemAdmin = request.IsSystemAdmin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        groups.Add(group);
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.GroupCreated, true, target: group.Name,
            details: $"IsSystemAdmin={group.IsSystemAdmin}", ct: ct);

        return Result.Ok(new GroupDto(group.GroupId, group.Name, group.Description, group.IsSystemAdmin, group.IsActive, 0, 0, group.CreatedAt));
    }

    public async Task<Result<GroupDto>> UpdateAsync(int groupId, UpdateGroupRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can update groups."));
        }

        var validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var group = await groups.GetByIdWithDetailsAsync(groupId, ct);
        if (group is null)
        {
            return Result.Fail(AppError.NotFound($"Group {groupId} was not found."));
        }

        var name = request.Name.Trim();
        if (await groups.NameExistsAsync(name, groupId, ct))
        {
            return Result.Fail(AppError.Conflict($"Group '{name}' already exists."));
        }

        group.Name = name;
        group.Description = request.Description?.Trim();
        group.IsSystemAdmin = request.IsSystemAdmin;
        group.IsActive = request.IsActive;

        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.GroupUpdated, true, target: group.Name,
            details: $"IsSystemAdmin={group.IsSystemAdmin}, Active={group.IsActive}", ct: ct);

        return Result.Ok(new GroupDto(group.GroupId, group.Name, group.Description, group.IsSystemAdmin, group.IsActive,
            group.UserGroups.Count, group.GroupAccesses.Count, group.CreatedAt));
    }

    public async Task<Result> AddMemberAsync(int groupId, AssignGroupMemberRequest request, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can modify group membership."));
        }

        var group = await groups.GetByIdAsync(groupId, ct);
        if (group is null)
        {
            return Result.Fail(AppError.NotFound($"Group {groupId} was not found."));
        }

        var user = await users.GetByIdWithGroupsAsync(request.UserId, ct);
        if (user is null)
        {
            return Result.Fail(AppError.NotFound($"User {request.UserId} was not found."));
        }

        if (await groups.GetMemberAsync(groupId, request.UserId, ct) is not null)
        {
            return Result.Ok();
        }

        groups.AddMember(new UserGroup
        {
            GroupId = groupId,
            UserId = request.UserId,
            AssignedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.GroupMemberAdded, true, target: $"{group.Name}/{user.UserName}", ct: ct);
        return Result.Ok();
    }

    public async Task<Result> RemoveMemberAsync(int groupId, int userId, CancellationToken ct = default)
    {
        if (!currentUser.IsSystemAdmin)
        {
            return Result.Fail(AppError.Forbidden("Only system administrators can modify group membership."));
        }

        var group = await groups.GetByIdAsync(groupId, ct);
        if (group is null)
        {
            return Result.Fail(AppError.NotFound($"Group {groupId} was not found."));
        }

        if (group.IsSystemAdmin && currentUser.UserId == userId)
        {
            return Result.Fail(AppError.Validation("You cannot remove yourself from a System Admin group."));
        }

        var membership = await groups.GetMemberAsync(groupId, userId, ct);
        if (membership is null)
        {
            return Result.Fail(AppError.NotFound("User is not a member of this group."));
        }

        groups.RemoveMember(membership);
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.GroupMemberRemoved, true, target: $"{group.Name}/user:{userId}", ct: ct);
        return Result.Ok();
    }

    public async Task<Result<GroupAccessDto>> SetAccessAsync(int groupId, SetGroupAccessRequest request, CancellationToken ct = default)
    {
        var group = await groups.GetByIdAsync(groupId, ct);
        if (group is null)
        {
            return Result.Fail(AppError.NotFound($"Group {groupId} was not found."));
        }

        if (!await CanManageAppAccessAsync(request.ApplicationId, request.EnvironmentId, ct))
        {
            return Result.Fail(AppError.Forbidden("System Admin or application Admin role is required to manage access."));
        }

        var validation = await accessValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result.Fail(AppError.FromValidation(validation));
        }

        var app = await applications.GetByIdAsync(request.ApplicationId, ct);
        var env = await environments.GetByIdAsync(request.EnvironmentId, ct);
        if (app is null || env is null)
        {
            return Result.Fail(AppError.NotFound("Application or environment was not found."));
        }

        var role = AppRoles.Parse(request.Role).ToDbString();
        var existing = await groups.GetAccessRuleAsync(groupId, app.ApplicationId, env.EnvironmentId, ct);
        if (existing is null)
        {
            groups.AddAccessRule(new GroupAccess
            {
                GroupId = groupId,
                ApplicationId = app.ApplicationId,
                EnvironmentId = env.EnvironmentId,
                Role = role
            });
        }
        else
        {
            existing.Role = role;
        }

        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.GroupAccessSet, true, app.ApplicationId, env.EnvironmentId,
            $"{group.Name}->{app.Code}/{env.Name}", role, ct: ct);

        return Result.Ok(new GroupAccessDto(groupId, app.ApplicationId, app.Code, env.EnvironmentId, env.Name, role));
    }

    public async Task<Result> RemoveAccessAsync(int groupId, int applicationId, int environmentId, CancellationToken ct = default)
    {
        if (!await CanManageAppAccessAsync(applicationId, environmentId, ct))
        {
            return Result.Fail(AppError.Forbidden("System Admin or application Admin role is required to manage access."));
        }

        var rule = await groups.GetAccessRuleAsync(groupId, applicationId, environmentId, ct);
        if (rule is null)
        {
            return Result.Fail(AppError.NotFound("Access rule was not found."));
        }

        groups.RemoveAccessRule(rule);
        await uow.SaveChangesAsync(ct);
        await audit.LogAsync(AuditActions.GroupAccessRemoved, true, applicationId, environmentId, $"group:{groupId}", ct: ct);
        return Result.Ok();
    }

    private async Task<bool> CanManageAppAccessAsync(int applicationId, int environmentId, CancellationToken ct)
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
        return role == AppRole.Admin;
    }

    private static GroupDetailDto MapDetail(Group g) =>
        new(
            g.GroupId,
            g.Name,
            g.Description,
            g.IsSystemAdmin,
            g.IsActive,
            g.CreatedAt,
            g.UserGroups
                .Select(ug => ug.User)
                .OrderBy(u => u.UserName)
                .Select(u => new GroupMemberDto(u.UserId, u.UserName, u.DisplayName, u.IsActive))
                .ToList(),
            g.GroupAccesses
                .OrderBy(ga => ga.Application.Code)
                .ThenBy(ga => ga.Environment.SortOrder)
                .Select(ga => new GroupAccessDto(
                    ga.GroupId,
                    ga.ApplicationId,
                    ga.Application.Code,
                    ga.EnvironmentId,
                    ga.Environment.Name,
                    ga.Role))
                .ToList());
}
