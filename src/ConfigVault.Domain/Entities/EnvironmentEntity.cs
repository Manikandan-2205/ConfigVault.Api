namespace ConfigVault.Domain.Entities;

public sealed class EnvironmentEntity
{
    public int EnvironmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public ICollection<Setting> Settings { get; set; } = [];
    public ICollection<ApiClient> ApiClients { get; set; } = [];
    public ICollection<GroupAccess> GroupAccesses { get; set; } = [];
}
