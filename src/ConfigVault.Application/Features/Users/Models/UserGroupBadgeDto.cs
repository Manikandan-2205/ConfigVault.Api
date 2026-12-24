namespace ConfigVault.Application.Features.Users.Models;

public sealed record UserGroupBadgeDto(
    int GroupId,
    string Name,
    bool IsSystemAdmin);
