using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ConfigVault.Api.Middleware;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Security;
using ConfigVault.Domain.Enums;

namespace ConfigVault.Api.Services;

public sealed class HttpCurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string ActorType =>
        Principal?.FindFirstValue(VaultClaimTypes.ActorType) ?? ActorTypes.System;

    public string ActorName =>
        Principal?.FindFirstValue(VaultClaimTypes.Name)
        ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
        ?? Principal?.FindFirstValue(ClaimTypes.Name)
        ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? "anonymous";

    public int? UserId => ParseInt(VaultClaimTypes.UserId);

    public int? ApiClientId => ParseInt(VaultClaimTypes.ApiClientId);

    public string? ClientId => Principal?.FindFirstValue(VaultClaimTypes.ClientId);

    public int? ApplicationId => ParseInt(VaultClaimTypes.ApplicationId);

    public string? ApplicationCode => Principal?.FindFirstValue(VaultClaimTypes.ApplicationCode);

    public int? EnvironmentId => ParseInt(VaultClaimTypes.EnvironmentId);

    public string? EnvironmentName => Principal?.FindFirstValue(VaultClaimTypes.EnvironmentName);

    public bool IsSystemAdmin =>
        string.Equals(Principal?.FindFirstValue(VaultClaimTypes.IsSystemAdmin), "true", StringComparison.OrdinalIgnoreCase);

    public bool IsClientVisibleOnly =>
        string.Equals(Principal?.FindFirstValue(VaultClaimTypes.ClientVisibleOnly), "true", StringComparison.OrdinalIgnoreCase);

    public string? TokenPurpose => Principal?.FindFirstValue(VaultClaimTypes.TokenPurpose);

    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? CorrelationId =>
        accessor.HttpContext?.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
        ?? accessor.HttpContext?.TraceIdentifier;

    private int? ParseInt(string claimType) =>
        int.TryParse(Principal?.FindFirstValue(claimType), out var value) ? value : null;
}
