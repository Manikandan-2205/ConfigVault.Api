namespace ConfigVault.Application.Features.Users.Models;

public sealed record CurrentProfileDto(
    int UserId,
    string UserName,
    string DisplayName,
    string? Email,
    bool IsWindowsAccount,
    bool MfaEnabled,
    bool IsSystemAdmin,
    IReadOnlyList<string> Groups);
