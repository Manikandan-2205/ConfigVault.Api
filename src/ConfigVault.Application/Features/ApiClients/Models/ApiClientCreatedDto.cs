namespace ConfigVault.Application.Features.ApiClients.Models;

/// <summary>
/// Plaintext ClientSecret is returned ONLY ONCE at creation or rotation.
/// </summary>
public sealed record ApiClientCreatedDto(
    ApiClientDto Client,
    string? ClientSecret);
