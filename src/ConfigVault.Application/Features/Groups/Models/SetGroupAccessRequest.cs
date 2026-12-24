namespace ConfigVault.Application.Features.Groups.Models;

public sealed record SetGroupAccessRequest(
    int ApplicationId,
    int EnvironmentId,
    string Role);
