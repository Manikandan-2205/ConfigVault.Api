using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Application.Features.Groups.Models;
using ConfigVault.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ConfigVault.Infrastructure.Persistence.Repositories;

internal sealed class GroupRepository(ConfigVaultDbContext db) : IGroupRepository
{
    public Task<List<GroupDto>> GetSummariesAsync(CancellationToken ct = default) =>
        db.Groups
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new GroupDto(
                g.GroupId,
                g.Name,
                g.Description,
                g.IsSystemAdmin,
                g.IsActive,
                g.UserGroups.Count,
                g.GroupAccesses.Count,
                g.CreatedAt))
            .ToListAsync(ct);

    public Task<Group?> GetByIdWithDetailsAsync(int groupId, CancellationToken ct = default) =>
        db.Groups
            .Include(g => g.UserGroups)
            .ThenInclude(ug => ug.User)
            .Include(g => g.GroupAccesses)
            .ThenInclude(ga => ga.Application)
            .Include(g => g.GroupAccesses)
            .ThenInclude(ga => ga.Environment)
            .FirstOrDefaultAsync(g => g.GroupId == groupId, ct);

    public Task<Group?> GetByIdAsync(int groupId, CancellationToken ct = default) =>
        db.Groups.FirstOrDefaultAsync(g => g.GroupId == groupId, ct);

    public Task<List<Group>> GetByIdsAsync(IEnumerable<int> groupIds, CancellationToken ct = default)
    {
        var ids = groupIds.ToList();
        return db.Groups.Where(g => ids.Contains(g.GroupId)).ToListAsync(ct);
    }

    public Task<bool> NameExistsAsync(string name, int? excludeGroupId = null, CancellationToken ct = default) =>
        db.Groups.AnyAsync(g => g.Name == name && (!excludeGroupId.HasValue || g.GroupId != excludeGroupId.Value), ct);

    public Task<UserGroup?> GetMemberAsync(int groupId, int userId, CancellationToken ct = default) =>
        db.UserGroups.FirstOrDefaultAsync(ug => ug.GroupId == groupId && ug.UserId == userId, ct);

    public Task<GroupAccess?> GetAccessRuleAsync(int groupId, int applicationId, int environmentId, CancellationToken ct = default) =>
        db.GroupAccesses.FirstOrDefaultAsync(
            ga => ga.GroupId == groupId && ga.ApplicationId == applicationId && ga.EnvironmentId == environmentId, ct);

    public Task<int> CountActiveAsync(CancellationToken ct = default) =>
        db.Groups.CountAsync(g => g.IsActive, ct);

    public void Add(Group group) => db.Groups.Add(group);

    public void AddMember(UserGroup membership) => db.UserGroups.Add(membership);

    public void RemoveMember(UserGroup membership) => db.UserGroups.Remove(membership);

    public void AddAccessRule(GroupAccess rule) => db.GroupAccesses.Add(rule);

    public void RemoveAccessRule(GroupAccess rule) => db.GroupAccesses.Remove(rule);
}
