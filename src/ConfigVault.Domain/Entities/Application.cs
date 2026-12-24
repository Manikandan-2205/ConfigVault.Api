namespace ConfigVault.Domain.Entities;

public sealed class Application
{
    public int ApplicationId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ApplicationKey> Keys { get; set; } = [];
    public ICollection<Setting> Settings { get; set; } = [];
    public ICollection<ApiClient> ApiClients { get; set; } = [];
    public ICollection<GroupAccess> GroupAccesses { get; set; } = [];
}
