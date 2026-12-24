namespace ConfigVault.Application.Features.Auth.Models;

public sealed record TokenResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    string ActorType,
    string Subject,
    string? ApplicationCode = null,
    string? EnvironmentName = null,
    bool IsSystemAdmin = false,
    bool MfaEnabled = false);
