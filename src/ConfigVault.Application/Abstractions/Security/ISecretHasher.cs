namespace ConfigVault.Application.Abstractions.Security;

public interface ISecretHasher
{
    (string PlainSecret, byte[] Hash, byte[] Salt) GenerateSecret();
    bool Verify(string plainSecret, byte[] storedHash, byte[] storedSalt);
}
