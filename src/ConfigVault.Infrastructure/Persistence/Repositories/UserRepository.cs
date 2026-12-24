using ConfigVault.Application.Abstractions.Persistence;
using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ConfigVault.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(ConfigVaultDbContext db) : IUserRepository
{
    public Task<List<User>> GetAllWithGroupsAsync(CancellationToken ct = default) =>
        db.Users
            .AsNoTracking()
            .Include(u => u.UserGroups)
            .ThenInclude(ug => ug.Group)
            .OrderBy(u => u.UserName)
            .ToListAsync(ct);

    public Task<User?> GetByIdWithGroupsAsync(int userId, CancellationToken ct = default) =>
        db.Users
            .Include(u => u.UserGroups)
            .ThenInclude(ug => ug.Group)
            .ThenInclude(g => g.GroupAccesses)
            .FirstOrDefaultAsync(u => u.UserId == userId, ct);

    public Task<User?> GetByUserNameWithGroupsAsync(string userName, CancellationToken ct = default) =>
        db.Users
            .Include(u => u.UserGroups)
            .ThenInclude(ug => ug.Group)
            .FirstOrDefaultAsync(u => u.UserName == userName, ct);

    public Task<User?> GetByWindowsSidWithGroupsAsync(string windowsSid, CancellationToken ct = default) =>
        db.Users
            .Include(u => u.UserGroups)
            .ThenInclude(ug => ug.Group)
            .FirstOrDefaultAsync(u => u.WindowsSid == windowsSid, ct);

    public Task<bool> UserNameExistsAsync(string userName, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.UserName == userName, ct);

    public async Task<AppRole> GetEffectiveRoleAsync(int userId, int applicationId, int environmentId, CancellationToken ct = default)
    {
        var roleStrings = await db.UserGroups
            .AsNoTracking()
            .Where(ug => ug.UserId == userId && ug.Group.IsActive)
            .SelectMany(ug => ug.Group.GroupAccesses)
            .Where(ga => ga.ApplicationId == applicationId && ga.EnvironmentId == environmentId)
            .Select(ga => ga.Role)
            .ToListAsync(ct);

        var maxRole = AppRole.None;
        foreach (var roleStr in roleStrings)
        {
            var parsed = AppRoles.Parse(roleStr);
            if (parsed > maxRole)
            {
                maxRole = parsed;
            }
        }

        return maxRole;
    }

    public Task<bool> IsSystemAdminAsync(int userId, CancellationToken ct = default) =>
        db.UserGroups
            .AsNoTracking()
            .AnyAsync(ug => ug.UserId == userId && ug.Group.IsActive && ug.Group.IsSystemAdmin, ct);

    public Task<int> CountActiveAsync(CancellationToken ct = default) =>
        db.Users.CountAsync(u => u.IsActive, ct);

    public void Add(User user) => db.Users.Add(user);

    public void RemoveUserGroups(IEnumerable<UserGroup> memberships) => db.UserGroups.RemoveRange(memberships);

    public void AddUserGroup(UserGroup membership) => db.UserGroups.Add(membership);
}
