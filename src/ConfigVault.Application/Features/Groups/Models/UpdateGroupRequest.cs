namespace ConfigVault.Application.Features.Groups.Models;

public sealed record UpdateGroupRequest(
    string Name,
    string? Description,
    bool IsSystemAdmin,
    bool IsActive);
