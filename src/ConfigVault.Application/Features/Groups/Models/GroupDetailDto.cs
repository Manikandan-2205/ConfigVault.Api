namespace ConfigVault.Application.Features.Groups.Models;

public sealed record GroupDetailDto(
    int GroupId,
    string Name,
    string? Description,
    bool IsSystemAdmin,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<GroupMemberDto> Members,
    IReadOnlyList<GroupAccessDto> AccessRules);
