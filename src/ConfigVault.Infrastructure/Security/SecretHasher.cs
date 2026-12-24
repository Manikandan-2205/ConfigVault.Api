using System.Security.Cryptography;
using System.Text;
using ConfigVault.Application.Abstractions.Security;

namespace ConfigVault.Infrastructure.Security;

/// <summary>
/// Generates high-entropy 256-bit API client secrets and stores only their salted HMAC-SHA256 hash.
/// </summary>
public sealed class SecretHasher : ISecretHasher
{
    private const int SecretByteLength = 32;
    private const int SaltByteLength = 32;

    public (string PlainSecret, byte[] Hash, byte[] Salt) GenerateSecret()
    {
        var raw = RandomNumberGenerator.GetBytes(SecretByteLength);
        var plain = "cv_" + Convert.ToBase64String(raw)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        CryptographicOperations.ZeroMemory(raw);

        var salt = RandomNumberGenerator.GetBytes(SaltByteLength);
        var hash = ComputeHash(plain, salt);
        return (plain, hash, salt);
    }

    public bool Verify(string plainSecret, byte[] storedHash, byte[] storedSalt)
    {
        var computed = ComputeHash(plainSecret, storedSalt);
        return CryptographicOperations.FixedTimeEquals(computed, storedHash);
    }

    private static byte[] ComputeHash(string plainSecret, byte[] salt)
    {
        using var hmac = new HMACSHA256(salt);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(plainSecret));
    }
}
