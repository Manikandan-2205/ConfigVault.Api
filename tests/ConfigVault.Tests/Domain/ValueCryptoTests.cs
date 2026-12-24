using System.Security.Cryptography;
using ConfigVault.Domain.Security;
using Xunit;

namespace ConfigVault.Tests.Domain;

public sealed class ValueCryptoTests
{
    [Fact]
    public void EncryptAndDecrypt_RoundTrips_WithUniqueNoncePerEncryption()
    {
        var key = RandomNumberGenerator.GetBytes(ValueCrypto.KeySizeBytes);
        var context = ValueCrypto.BuildContext(1, 3, "ConnectionStrings:Main", 1);

        var (c1, n1, t1) = ValueCrypto.Encrypt(key, "Server=sql;Password=secret;", context);
        var (c2, n2, t2) = ValueCrypto.Encrypt(key, "Server=sql;Password=secret;", context);

        Assert.NotEqual(n1, n2);
        Assert.NotEqual(c1, c2);
        Assert.Equal("Server=sql;Password=secret;", ValueCrypto.Decrypt(key, c1, n1, t1, context));
        Assert.Equal("Server=sql;Password=secret;", ValueCrypto.Decrypt(key, c2, n2, t2, context));
    }

    [Fact]
    public void Decrypt_RejectsCipherCopiedToDifferentRowOrVersion()
    {
        var key = RandomNumberGenerator.GetBytes(ValueCrypto.KeySizeBytes);
        var originalCtx = ValueCrypto.BuildContext(1, 1, "Smtp:Password", 1);
        var (cipher, nonce, tag) = ValueCrypto.Encrypt(key, "super-secret", originalCtx);

        Assert.ThrowsAny<CryptographicException>(() =>
            ValueCrypto.Decrypt(key, cipher, nonce, tag, ValueCrypto.BuildContext(2, 1, "Smtp:Password", 1)));
        Assert.ThrowsAny<CryptographicException>(() =>
            ValueCrypto.Decrypt(key, cipher, nonce, tag, ValueCrypto.BuildContext(1, 2, "Smtp:Password", 1)));
        Assert.ThrowsAny<CryptographicException>(() =>
            ValueCrypto.Decrypt(key, cipher, nonce, tag, ValueCrypto.BuildContext(1, 1, "Other:Key", 1)));
        Assert.ThrowsAny<CryptographicException>(() =>
            ValueCrypto.Decrypt(key, cipher, nonce, tag, ValueCrypto.BuildContext(1, 1, "Smtp:Password", 2)));
    }
}
