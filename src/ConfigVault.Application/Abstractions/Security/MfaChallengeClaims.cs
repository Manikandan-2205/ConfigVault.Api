namespace ConfigVault.Application.Abstractions.Security;

public sealed record MfaChallengeClaims(int UserId, string UserName);
