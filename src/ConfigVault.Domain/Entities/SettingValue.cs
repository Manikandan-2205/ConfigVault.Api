namespace ConfigVault.Domain.Entities;

public sealed class SettingValue
{
    public long SettingValueId { get; set; }
    public int SettingId { get; set; }
    public int Version { get; set; }
    public byte[] CipherValue { get; set; } = [];
    public byte[] Nonce { get; set; } = [];
    public byte[] AuthTag { get; set; } = [];
    public int ApplicationKeyId { get; set; }
    public string? ChangeNote { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Setting Setting { get; set; } = null!;
    public ApplicationKey ApplicationKey { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
}
