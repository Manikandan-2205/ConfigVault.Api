namespace ConfigVault.Application.Features.Auth.Models;

public sealed record MfaVerifyRequest(
    string ChallengeToken,
    string Code);
