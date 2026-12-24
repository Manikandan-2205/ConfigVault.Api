using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using ConfigVault.Application.Abstractions.Security;
using ConfigVault.Domain.Security;

namespace ConfigVault.Infrastructure.Security;

public sealed class EnvelopeEncryptionService(KeyCertificateProvider certs) : IEnvelopeEncryptionService
{
    public string ActiveKeyWrappingThumbprint =>
        certs.ActiveKeyWrappingCertificate.Thumbprint.ToUpperInvariant();

    public byte[] GenerateDataKey() => RandomNumberGenerator.GetBytes(ValueCrypto.KeySizeBytes);

    public byte[] WrapKey(ReadOnlySpan<byte> dataKey)
    {
        using var rsa = certs.ActiveKeyWrappingCertificate.GetRSAPublicKey()
            ?? throw new InvalidOperationException("Key wrapping certificate does not contain an RSA public key.");
        return rsa.Encrypt(dataKey, RSAEncryptionPadding.OaepSHA256);
    }

    public byte[] UnwrapKey(byte[] wrappedKey, string certThumbprint)
    {
        var cert = certs.GetKeyWrappingCertificate(certThumbprint);
        using var rsa = cert.GetRSAPrivateKey()
            ?? throw new InvalidOperationException($"Key wrapping certificate '{certThumbprint}' does not contain an RSA private key.");
        return rsa.Decrypt(wrappedKey, RSAEncryptionPadding.OaepSHA256);
    }

    public byte[] EncryptMfaSecret(string base32Secret)
    {
        var bytes = Encoding.UTF8.GetBytes(base32Secret);
        try
        {
            return WrapKey(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public string DecryptMfaSecret(byte[] encryptedSecret)
    {
        var plain = UnwrapKey(encryptedSecret, ActiveKeyWrappingThumbprint);
        try
        {
            return Encoding.UTF8.GetString(plain);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }
}
