namespace ConfigVault.Application.Abstractions.Security;

public interface ITotpService
{
    string GenerateSecretBase32();
    string BuildOtpAuthUri(string issuer, string accountName, string secretBase32);
    bool VerifyCode(string secretBase32, string code, DateTimeOffset? utcNow = null);
}
