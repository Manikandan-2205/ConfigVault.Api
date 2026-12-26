using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Application.Common.Options;
using ConfigVault.Application.Common.Security;
using ConfigVault.Domain.Enums;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ConfigVault.Infrastructure.Security;

public sealed class JwtTokenService(KeyCertificateProvider certs, IOptions<JwtOptions> options) : IJwtTokenService
{
    private readonly JwtOptions _options = options.Value;
    private readonly JwtSecurityTokenHandler _handler = new();

    public IssuedJwt IssueAppToken(
        int apiClientId,
        string clientId,
        int applicationId,
        string applicationCode,
        int environmentId,
        string environmentName)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, clientId),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(VaultClaimTypes.ActorType, ActorTypes.Client),
            new Claim(VaultClaimTypes.TokenPurpose, VaultClaimTypes.PurposeAccess),
            new Claim(VaultClaimTypes.ApiClientId, apiClientId.ToString()),
            new Claim(VaultClaimTypes.ClientId, clientId),
            new Claim(VaultClaimTypes.ApplicationId, applicationId.ToString()),
            new Claim(VaultClaimTypes.ApplicationCode, applicationCode),
            new Claim(VaultClaimTypes.EnvironmentId, environmentId.ToString()),
            new Claim(VaultClaimTypes.EnvironmentName, environmentName),
            new Claim(VaultClaimTypes.ClientVisibleOnly, "false")
        };

        return CreateToken(claims, TimeSpan.FromMinutes(_options.TokenLifetimeMinutes));
    }

    public IssuedJwt IssueDesktopUserToken(
        int userId,
        string userName,
        int applicationId,
        string applicationCode,
        int environmentId,
        string environmentName)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(VaultClaimTypes.ActorType, ActorTypes.DesktopUser),
            new Claim(VaultClaimTypes.TokenPurpose, VaultClaimTypes.PurposeAccess),
            new Claim(VaultClaimTypes.UserId, userId.ToString()),
            new Claim(VaultClaimTypes.ApplicationId, applicationId.ToString()),
            new Claim(VaultClaimTypes.ApplicationCode, applicationCode),
            new Claim(VaultClaimTypes.EnvironmentId, environmentId.ToString()),
            new Claim(VaultClaimTypes.EnvironmentName, environmentName),
            new Claim(VaultClaimTypes.ClientVisibleOnly, "true")
        };

        return CreateToken(claims, TimeSpan.FromMinutes(_options.TokenLifetimeMinutes));
    }

    public IssuedJwt IssueAdminUserToken(int userId, string userName, bool isSystemAdmin, bool mfaEnabled)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(VaultClaimTypes.Name, userName),
            new(VaultClaimTypes.ActorType, ActorTypes.User),
            new(VaultClaimTypes.TokenPurpose, VaultClaimTypes.PurposeAccess),
            new(VaultClaimTypes.UserId, userId.ToString()),
            new(VaultClaimTypes.IsSystemAdmin, isSystemAdmin ? "true" : "false"),
            new(VaultClaimTypes.MfaEnabled, mfaEnabled ? "true" : "false")
        };

        if (isSystemAdmin)
        {
            claims.Add(new Claim(VaultClaimTypes.Role, "SystemAdmin"));
        }

        return CreateToken(claims, TimeSpan.FromMinutes(_options.TokenLifetimeMinutes));
    }

    public IssuedJwt IssueMfaChallengeToken(int userId, string userName)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(VaultClaimTypes.ActorType, ActorTypes.User),
            new Claim(VaultClaimTypes.TokenPurpose, VaultClaimTypes.PurposeMfaVerify),
            new Claim(VaultClaimTypes.UserId, userId.ToString())
        };

        return CreateToken(claims, TimeSpan.FromMinutes(_options.MfaChallengeLifetimeMinutes));
    }

    public MfaChallengeClaims? ValidateMfaChallengeToken(string challengeToken)
    {
        try
        {
            var key = new X509SecurityKey(certs.JwtSigningCertificate);
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _options.Issuer,
                ValidateAudience = true,
                ValidAudience = _options.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            var principal = _handler.ValidateToken(challengeToken, validationParameters, out _);
            var purpose = principal.FindFirst(VaultClaimTypes.TokenPurpose)?.Value;
            if (!string.Equals(purpose, VaultClaimTypes.PurposeMfaVerify, StringComparison.Ordinal))
            {
                return null;
            }

            var userIdStr = principal.FindFirst(VaultClaimTypes.UserId)?.Value;
            var sub = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            if (!int.TryParse(userIdStr, out var userId) || string.IsNullOrWhiteSpace(sub))
            {
                return null;
            }

            return new MfaChallengeClaims(userId, sub);
        }
        catch
        {
            return null;
        }
    }

    private IssuedJwt CreateToken(IEnumerable<Claim> claims, TimeSpan lifetime)
    {
        var now = DateTime.UtcNow;
        var expires = now.Add(lifetime);
        var creds = new SigningCredentials(new X509SecurityKey(certs.JwtSigningCertificate), SecurityAlgorithms.RsaSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        return new IssuedJwt(_handler.WriteToken(token), new DateTimeOffset(expires, TimeSpan.Zero));
    }
}
