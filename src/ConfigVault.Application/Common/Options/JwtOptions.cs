namespace ConfigVault.Application.Common.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ConfigVault.Api";
    public string Audience { get; set; } = "ConfigVault.Clients";
    public int TokenLifetimeMinutes { get; set; } = 15;
    public int MfaChallengeLifetimeMinutes { get; set; } = 5;
}
