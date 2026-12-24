namespace ConfigVault.Domain.Entities;

public sealed class ApplicationKey
{
    public int ApplicationKeyId { get; set; }
    public int ApplicationId { get; set; }
    public int KeyVersion { get; set; }
    public byte[] WrappedKey { get; set; } = [];
    public string CertThumbprint { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Application Application { get; set; } = null!;
    public ICollection<SettingValue> SettingValues { get; set; } = [];
}
