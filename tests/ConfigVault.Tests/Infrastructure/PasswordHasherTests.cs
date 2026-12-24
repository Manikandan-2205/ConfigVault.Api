using ConfigVault.Infrastructure.Security;
using Xunit;

namespace ConfigVault.Tests.Infrastructure;

public sealed class PasswordHasherTests
{
    [Fact]
    public void HashAndVerify_ValidatesWithUniqueSalt()
    {
        var pwHasher = new PasswordHasherService();
        var hash1 = pwHasher.Hash("Strong!Pass123");
        var hash2 = pwHasher.Hash("Strong!Pass123");

        Assert.NotEqual(hash1, hash2);
        Assert.True(pwHasher.Verify("Strong!Pass123", hash1));
        Assert.False(pwHasher.Verify("Wrong!Pass123", hash1));
    }
}
