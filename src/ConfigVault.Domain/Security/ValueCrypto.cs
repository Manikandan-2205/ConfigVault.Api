using System.Security.Cryptography;
using System.Text;

namespace ConfigVault.Domain.Security;

/// <summary>
/// Per-value AES-256-GCM encryption bound to (ApplicationId, EnvironmentId, KeyName, Version).
/// A ciphertext copied to any other row or version fails authentication tag verification.
/// </summary>
public static class ValueCrypto
{
    public const int KeySizeBytes = 32;
    public const int NonceSizeBytes = 12;
    public const int TagSizeBytes = 16;

    public static string BuildContext(int applicationId, int environmentId, string keyName, int version) =>
        $"{applicationId}|{environmentId}|{keyName}|{version}";

    public static (byte[] Cipher, byte[] Nonce, byte[] Tag) Encrypt(
        ReadOnlySpan<byte> dataKey,
        string plainText,
        string context)
    {
        if (dataKey.Length != KeySizeBytes)
        {
            throw new ArgumentException($"Data key must be {KeySizeBytes} bytes.", nameof(dataKey));
        }

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        try
        {
            var nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes);
            var cipher = new byte[plainBytes.Length];
            var tag = new byte[TagSizeBytes];
            var aad = Encoding.UTF8.GetBytes(context);

            using var aes = new AesGcm(dataKey, TagSizeBytes);
            aes.Encrypt(nonce, plainBytes, cipher, tag, aad);
            return (cipher, nonce, tag);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
        }
    }

    public static string Decrypt(
        ReadOnlySpan<byte> dataKey,
        ReadOnlySpan<byte> cipher,
        ReadOnlySpan<byte> nonce,
        ReadOnlySpan<byte> tag,
        string context)
    {
        if (dataKey.Length != KeySizeBytes)
        {
            throw new ArgumentException($"Data key must be {KeySizeBytes} bytes.", nameof(dataKey));
        }

        var plainBytes = new byte[cipher.Length];
        try
        {
            var aad = Encoding.UTF8.GetBytes(context);
            using var aes = new AesGcm(dataKey, TagSizeBytes);
            aes.Decrypt(nonce, cipher, tag, plainBytes, aad);
            return Encoding.UTF8.GetString(plainBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
        }
    }
}
