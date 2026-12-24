using ConfigVault.Domain.Entities;
using ConfigVault.Domain.Enums;

namespace ConfigVault.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<List<User>> GetAllWithGroupsAsync(CancellationToken ct = default);
    Task<User?> GetByIdWithGroupsAsync(int userId, CancellationToken ct = default);
    Task<User?> GetByUserNameWithGroupsAsync(string userName, CancellationToken ct = default);
    Task<User?> GetByWindowsSidWithGroupsAsync(string windowsSid, CancellationToken ct = default);
    Task<bool> UserNameExistsAsync(string userName, CancellationToken ct = default);
    Task<AppRole> GetEffectiveRoleAsync(int userId, int applicationId, int environmentId, CancellationToken ct = default);
    Task<bool> IsSystemAdminAsync(int userId, CancellationToken ct = default);
    Task<int> CountActiveAsync(CancellationToken ct = default);
    void Add(User user);
    void RemoveUserGroups(IEnumerable<UserGroup> memberships);
    void AddUserGroup(UserGroup membership);
}
