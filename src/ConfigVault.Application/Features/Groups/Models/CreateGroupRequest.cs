namespace ConfigVault.Application.Features.Groups.Models;

public sealed record CreateGroupRequest(
    string Name,
    string? Description,
    bool IsSystemAdmin = false);
