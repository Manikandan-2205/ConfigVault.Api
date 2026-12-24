namespace ConfigVault.Application.Features.Groups.Models;

public sealed record GroupDto(
    int GroupId,
    string Name,
    string? Description,
    bool IsSystemAdmin,
    bool IsActive,
    int MemberCount,
    int AccessRuleCount,
    DateTime CreatedAt);
