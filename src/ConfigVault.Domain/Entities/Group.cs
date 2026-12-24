namespace ConfigVault.Domain.Entities;

public sealed class Group
{
    public int GroupId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemAdmin { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<UserGroup> UserGroups { get; set; } = [];
    public ICollection<GroupAccess> GroupAccesses { get; set; } = [];
}
