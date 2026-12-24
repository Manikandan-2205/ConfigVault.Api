namespace ConfigVault.Application.Features.ApiClients.Models;

public sealed record ApiClientDto(
    int ApiClientId,
    string ClientId,
    string Name,
    int ApplicationId,
    string ApplicationCode,
    int EnvironmentId,
    string EnvironmentName,
    bool HasSecret,
    string? CertThumbprint,
    string? AllowedIps,
    DateTime? ExpiresAt,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastUsedAt);
