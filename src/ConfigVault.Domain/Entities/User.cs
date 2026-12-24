namespace ConfigVault.Domain.Entities;

public sealed class User
{
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PasswordHash { get; set; }
    public string? WindowsSid { get; set; }
    public byte[]? MfaSecretEncrypted { get; set; }
    public bool MfaEnabled { get; set; }
    public int FailedCount { get; set; }
    public DateTime? LockoutEndAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    public ICollection<UserGroup> UserGroups { get; set; } = [];
}
