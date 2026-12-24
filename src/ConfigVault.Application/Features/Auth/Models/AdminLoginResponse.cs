namespace ConfigVault.Application.Features.Auth.Models;

public sealed record AdminLoginResponse(
    bool MfaRequired,
    string? ChallengeToken,
    TokenResponse? Token);
