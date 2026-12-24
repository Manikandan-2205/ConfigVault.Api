namespace ConfigVault.Application.Features.ApiClients.Models;

public sealed record CreateApiClientRequest(
    string ClientId,
    string Name,
    int ApplicationId,
    int EnvironmentId,
    bool GenerateSecret = true,
    string? CertThumbprint = null,
    string? AllowedIps = null,
    DateTime? ExpiresAt = null);
