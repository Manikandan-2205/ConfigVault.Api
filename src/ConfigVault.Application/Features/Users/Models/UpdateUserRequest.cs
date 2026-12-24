namespace ConfigVault.Application.Features.Users.Models;

public sealed record UpdateUserRequest(
    string DisplayName,
    string? Email,
    string? WindowsSid,
    bool IsActive,
    IReadOnlyList<int>? GroupIds = null);
