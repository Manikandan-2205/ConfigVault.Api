using ConfigVault.Application.Features.Groups.Models;
using ConfigVault.Domain.Entities;

namespace ConfigVault.Application.Abstractions.Persistence;

public interface IGroupRepository
{
    Task<List<GroupDto>> GetSummariesAsync(CancellationToken ct = default);
    Task<Group?> GetByIdWithDetailsAsync(int groupId, CancellationToken ct = default);
    Task<Group?> GetByIdAsync(int groupId, CancellationToken ct = default);
    Task<List<Group>> GetByIdsAsync(IEnumerable<int> groupIds, CancellationToken ct = default);
    Task<bool> NameExistsAsync(string name, int? excludeGroupId = null, CancellationToken ct = default);
    Task<UserGroup?> GetMemberAsync(int groupId, int userId, CancellationToken ct = default);
    Task<GroupAccess?> GetAccessRuleAsync(int groupId, int applicationId, int environmentId, CancellationToken ct = default);
    Task<int> CountActiveAsync(CancellationToken ct = default);
    void Add(Group group);
    void AddMember(UserGroup membership);
    void RemoveMember(UserGroup membership);
    void AddAccessRule(GroupAccess rule);
    void RemoveAccessRule(GroupAccess rule);
}
