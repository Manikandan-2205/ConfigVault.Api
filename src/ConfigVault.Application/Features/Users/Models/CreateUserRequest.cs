namespace ConfigVault.Application.Features.Users.Models;

public sealed record CreateUserRequest(
    string UserName,
    string DisplayName,
    string? Email,
    string? Password,
    string? WindowsSid,
    IReadOnlyList<int>? GroupIds = null);
