namespace ConfigVault.Application.Abstractions.Security;

public sealed record IssuedJwt(string AccessToken, DateTimeOffset ExpiresAt);
