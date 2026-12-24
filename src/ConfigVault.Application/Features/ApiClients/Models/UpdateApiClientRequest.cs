namespace ConfigVault.Application.Features.ApiClients.Models;

public sealed record UpdateApiClientRequest(
    string Name,
    string? CertThumbprint,
    string? AllowedIps,
    DateTime? ExpiresAt,
    bool IsActive);
