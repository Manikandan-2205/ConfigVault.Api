namespace ConfigVault.Application.Common.Options;

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    public string? KeyWrappingCertThumbprint { get; set; }
    public string[] PreviousKeyWrappingCertThumbprints { get; set; } = [];
    public string? JwtSigningCertThumbprint { get; set; }
    public string CertificateStoreLocation { get; set; } = "LocalMachine";
    public string CertificateStoreName { get; set; } = "My";
    public int MaxFailedLoginAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public bool RequireClientCertificateForAppToken { get; set; }
    public string MfaIssuerName { get; set; } = "ConfigVault";
}
