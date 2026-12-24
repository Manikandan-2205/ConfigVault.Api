using ConfigVault.Infrastructure.Security;
using Xunit;

namespace ConfigVault.Tests.Infrastructure;

public sealed class SecretHasherTests
{
    [Fact]
    public void GenerateSecretAndVerify_ValidatesSaltedHash()
    {
        var secretHasher = new SecretHasher();
        var (plain, hash, salt) = secretHasher.GenerateSecret();

        Assert.StartsWith("cv_", plain);
        Assert.True(secretHasher.Verify(plain, hash, salt));
        Assert.False(secretHasher.Verify(plain + "x", hash, salt));
    }
}
