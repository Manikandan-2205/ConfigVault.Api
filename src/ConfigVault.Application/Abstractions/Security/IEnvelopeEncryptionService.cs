namespace ConfigVault.Application.Abstractions.Security;

public interface IEnvelopeEncryptionService
{
    string ActiveKeyWrappingThumbprint { get; }
    byte[] GenerateDataKey();
    byte[] WrapKey(ReadOnlySpan<byte> dataKey);
    byte[] UnwrapKey(byte[] wrappedKey, string certThumbprint);
    byte[] EncryptMfaSecret(string base32Secret);
    string DecryptMfaSecret(byte[] encryptedSecret);
}
