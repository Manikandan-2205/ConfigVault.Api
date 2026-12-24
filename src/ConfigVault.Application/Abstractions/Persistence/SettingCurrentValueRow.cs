namespace ConfigVault.Application.Abstractions.Persistence;

public sealed record SettingCurrentValueRow(
    int SettingId,
    int ApplicationId,
    int EnvironmentId,
    string KeyName,
    string ValueType,
    int Version,
    byte[] CipherValue,
    byte[] Nonce,
    byte[] AuthTag,
    int ApplicationKeyId,
    byte[] WrappedKey,
    string CertThumbprint);
