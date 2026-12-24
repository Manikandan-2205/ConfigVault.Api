namespace ConfigVault.Domain.Entities;

public sealed class UserGroup
{
    public int UserId { get; set; }
    public int GroupId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Group Group { get; set; } = null!;
}
