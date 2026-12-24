using ConfigVault.Infrastructure.Security;
using Xunit;

namespace ConfigVault.Tests.Infrastructure;

public sealed class TotpServiceTests
{
    [Fact]
    public void BuildOtpAuthUriAndVerify_GeneratesValidUriAndRejectsBadCode()
    {
        var totp = new TotpService();
        var secret = totp.GenerateSecretBase32();
        var uri = totp.BuildOtpAuthUri("ConfigVault", "admin", secret);

        Assert.StartsWith("otpauth://totp/ConfigVault:admin?secret=", uri);
        Assert.False(totp.VerifyCode(secret, "abcdef"));
        Assert.False(totp.VerifyCode(secret, "123"));
    }
}
