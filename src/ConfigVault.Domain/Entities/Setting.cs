namespace ConfigVault.Domain.Entities;

public sealed class Setting
{
    public int SettingId { get; set; }
    public int ApplicationId { get; set; }
    public int EnvironmentId { get; set; }
    public string KeyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ValueType { get; set; } = "string";
    public bool IsSecret { get; set; } = true;
    public bool IsClientVisible { get; set; }
    public int CurrentVersion { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Application Application { get; set; } = null!;
    public EnvironmentEntity Environment { get; set; } = null!;
    public ICollection<SettingValue> Values { get; set; } = [];
}
