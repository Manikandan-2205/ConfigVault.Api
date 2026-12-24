namespace ConfigVault.Application.Features.Auth.Models;

public sealed record AppTokenRequest(
    string ClientId,
    string? ClientSecret = null,
    string? ClientCertThumbprint = null);
