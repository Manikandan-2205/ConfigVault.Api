using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using ConfigVault.Application.Abstractions.Security;

namespace ConfigVault.Infrastructure.Security;

/// <summary>
/// RFC 6238 TOTP (6 digits, 30-second step, HMAC-SHA1, ±1 window tolerance) with Base32 encoding.
/// </summary>
public sealed class TotpService : ITotpService
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int StepSeconds = 30;
    private const int Digits = 6;

    public string GenerateSecretBase32() =>
        Base32Encode(RandomNumberGenerator.GetBytes(20));

    public string BuildOtpAuthUri(string issuer, string accountName, string secretBase32)
    {
        var escapedIssuer = Uri.EscapeDataString(issuer);
        var escapedAccount = Uri.EscapeDataString(accountName);
        return $"otpauth://totp/{escapedIssuer}:{escapedAccount}?secret={secretBase32}&issuer={escapedIssuer}&digits={Digits}&period={StepSeconds}";
    }

    public bool VerifyCode(string secretBase32, string code, DateTimeOffset? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != Digits || !code.All(char.IsAsciiDigit))
        {
            return false;
        }

        byte[] key;
        try
        {
            key = Base32Decode(secretBase32);
        }
        catch
        {
            return false;
        }

        try
        {
            var timestamp = (utcNow ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
            var counter = timestamp / StepSeconds;
            var codeBytes = Encoding.ASCII.GetBytes(code);
            var matched = false;

            for (var delta = -1; delta <= 1; delta++)
            {
                var expected = ComputeCode(key, counter + delta);
                var expectedBytes = Encoding.ASCII.GetBytes(expected);
                if (CryptographicOperations.FixedTimeEquals(codeBytes, expectedBytes))
                {
                    matched = true;
                }
            }

            return matched;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static string ComputeCode(byte[] key, long counter)
    {
        Span<byte> counterBytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);

        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(key, counterBytes, hash);

        var offset = hash[^1] & 0x0F;
        var binary =
            ((hash[offset] & 0x7F) << 24)
            | (hash[offset + 1] << 16)
            | (hash[offset + 2] << 8)
            | hash[offset + 3];

        var otp = binary % 1_000_000;
        return otp.ToString("D6");
    }

    private static string Base32Encode(ReadOnlySpan<byte> data)
    {
        var sb = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsLeft = 0;

        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                bitsLeft -= 5;
                sb.Append(Base32Alphabet[(buffer >> bitsLeft) & 0x1F]);
            }
        }

        if (bitsLeft > 0)
        {
            sb.Append(Base32Alphabet[(buffer << (5 - bitsLeft)) & 0x1F]);
        }

        return sb.ToString();
    }

    private static byte[] Base32Decode(string input)
    {
        var clean = input.Replace(" ", string.Empty, StringComparison.Ordinal)
                         .Replace("-", string.Empty, StringComparison.Ordinal)
                         .TrimEnd('=')
                         .ToUpperInvariant();

        var output = new List<byte>(clean.Length * 5 / 8);
        int buffer = 0, bitsLeft = 0;

        foreach (var c in clean)
        {
            var value = Base32Alphabet.IndexOf(c);
            if (value < 0)
            {
                throw new FormatException($"Invalid Base32 character '{c}'.");
            }

            buffer = (buffer << 5) | value;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bitsLeft -= 8;
                output.Add((byte)((buffer >> bitsLeft) & 0xFF));
            }
        }

        return output.ToArray();
    }
}
