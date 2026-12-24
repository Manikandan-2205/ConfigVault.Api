namespace ConfigVault.Application.Features.Applications.Models;

public sealed record UpdateApplicationRequest(
    string Name,
    string? Description,
    bool IsActive);
