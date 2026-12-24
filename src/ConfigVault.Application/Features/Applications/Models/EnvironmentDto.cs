namespace ConfigVault.Application.Features.Applications.Models;

public sealed record EnvironmentDto(
    int EnvironmentId,
    string Name,
    int SortOrder);
