using ConfigVault.Application.Features.Groups.Models;
using FluentResults;

namespace ConfigVault.Application.Features.Groups;

public interface IGroupService
{
    Task<Result<IReadOnlyList<GroupDto>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<GroupDetailDto>> GetByIdAsync(int groupId, CancellationToken ct = default);
    Task<Result<GroupDto>> CreateAsync(CreateGroupRequest request, CancellationToken ct = default);
    Task<Result<GroupDto>> UpdateAsync(int groupId, UpdateGroupRequest request, CancellationToken ct = default);
    Task<Result> AddMemberAsync(int groupId, AssignGroupMemberRequest request, CancellationToken ct = default);
    Task<Result> RemoveMemberAsync(int groupId, int userId, CancellationToken ct = default);
    Task<Result<GroupAccessDto>> SetAccessAsync(int groupId, SetGroupAccessRequest request, CancellationToken ct = default);
    Task<Result> RemoveAccessAsync(int groupId, int applicationId, int environmentId, CancellationToken ct = default);
}
