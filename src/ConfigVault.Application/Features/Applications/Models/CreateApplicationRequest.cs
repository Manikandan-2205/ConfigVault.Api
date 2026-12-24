namespace ConfigVault.Application.Features.Applications.Models;

public sealed record CreateApplicationRequest(
    string Code,
    string Name,
    string? Description);
