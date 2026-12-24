namespace ConfigVault.Application.Features.Groups.Models;

public sealed record GroupMemberDto(
    int UserId,
    string UserName,
    string DisplayName,
    bool IsActive);
