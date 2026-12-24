namespace ConfigVault.Application.Features.Users.Models;

public sealed record UserDto(
    int UserId,
    string UserName,
    string DisplayName,
    string? Email,
    string? WindowsSid,
    bool IsWindowsAccount,
    bool MfaEnabled,
    int FailedCount,
    DateTime? LockoutEndAt,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    IReadOnlyList<UserGroupBadgeDto> Groups);
